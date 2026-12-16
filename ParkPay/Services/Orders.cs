using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;

namespace ParkPay
{
    public sealed class OrderException : Exception
    {
        // Quote 不为 null 表示金额已变化，页面应展示新金额让用户重新确认。
        public readonly object Quote;
        public OrderException(string message,object quote=null):base(message){Quote=quote;}
    }

    // 订单在运营库（PP_PayOrder 等）和车场库（M_Order、BB_YiDongZhiFu、M_CARD）各写一份。
    // 车场库写法按旧存储过程 Proc_Order_ChePai（临停）与 Order_Chong（月卡）用 C# 参数化 SQL 重写，不调用存储过程。
    // 付款确认（运营库）与车场入账（车场库）分开：入账失败记为 failed，可重试，不重复写流水。
    public static class Orders
    {
        static readonly Random Random=new Random();
        const string TimeFormat="yyyy-MM-dd HH:mm:ss";
        static string Stamp(DateTime t){ return t.ToString(TimeFormat,CultureInfo.InvariantCulture); }

        // 旧系统订单号格式：CZ + 时间（毫秒）+ 4 位随机数。
        static string NewOrderNo(DateTime now)
        {
            int n; lock(Random)n=Random.Next(1000,10000);
            return "CZ"+now.ToString("yyyyMMddHHmmssfff",CultureInfo.InvariantCulture)+n;
        }

        public static string Create(string manage,LotSite site,string engine,string wallet,string plate,string card,int months,decimal expected,out decimal amount)
        {
            if(!site.DirectEnabled)throw new OrderException("本场暂未开通在线缴费，请到岗亭缴费");
            var merchant=PaySettings.Load(manage,site.LotCode,wallet);
            if(merchant==null)throw new OrderException("本场暂未开通"+(wallet=="wechat"?"微信":"支付宝")+"支付，请到岗亭缴费");
            var now=DateTime.Now;
            var orderNo=NewOrderNo(now);
            using(var lot=LotDatabase.Open(manage,site.LotCode)){
                var q=Parking.Quote(lot,site,engine,plate,card,now);
                if(q.Kind=="none")throw new OrderException(q.Message,Parking.View(q));
                string type;
                if(q.Kind=="monthly"){
                    if(months<1||months>12)throw new OrderException("请选择 1 至 12 个月");
                    amount=q.MonthlyAmount(months); type="chong";
                }else{ amount=q.Amount; months=0; type="pay"; }
                if(amount<=0)throw new OrderException("无需缴费",Parking.View(q));
                if(amount!=expected)throw new OrderException("停车费已更新为 ¥"+amount.ToString("0.00")+"，请确认后再支付",Parking.View(q));

                // 1. 运营库：平台订单（待支付、待入账）。
                using(var ops=new SqlConnection(manage)){
                    ops.Open();
                    LotDatabase.Exec(ops,null,@"INSERT INTO PP_PayOrder(OrderNo,LotCode,MerchantKey,Wallet,BizType,SourceRef,RequestKey,MonthCount,Amount)
                        VALUES (@v0,@v1,@v2,@v3,@v4,@v5,@v0,@v6,@v7)",
                        orderNo,site.LotCode,merchant.MerchantKey,wallet,type=="chong"?"monthly":"parking",
                        (q.Plate??"")+(q.CardNo==null?"":" 卡号 "+q.CardNo),type=="chong"?(object)months:null,amount);
                }
                // 2. 车场库：与旧系统一致写 M_Order（IsSet=-10 待支付），入账时据此写流水。
                try{
                    LotDatabase.Exec(lot,null,@"INSERT INTO M_Order(OrderGuid,OrderNo,ChePaiHao,CardNo,PayMoney,InnerTime,OutTime,CreateTime,IsSet,Type,nowtime,f_YouHuiJinE,t_YouHuiShiJian,YueFen)
                        VALUES (@v0,@v1,@v2,@v3,@v4,@v5,@v6,@v6,-10,@v7,@v6,@v8,@v9,@v10)",
                        Guid.NewGuid().ToString(),orderNo,q.Plate,q.CardNo,amount,Stamp(q.Start??now),Stamp(now),type,q.Discount,q.DiscountMinutes,months==0?1:months);
                }catch(SqlException){
                    Close(manage,orderNo);
                    throw new OrderException("车场系统暂时无法下单，请稍后再试或到岗亭缴费");
                }
                return orderNo;
            }
        }

        static void Close(string manage,string orderNo)
        {
            try{
                using(var ops=new SqlConnection(manage)){ ops.Open(); LotDatabase.Exec(ops,null,"UPDATE PP_PayOrder SET PayStatus='closed' WHERE OrderNo=@v0 AND PayStatus='pending'",orderNo); }
            }catch(SqlException e){ Trace.TraceError("关闭订单失败 "+orderNo+"："+e.Message); }
        }

        // 付款确认：回调验签通过后调用（本机预览由模拟回调调用）。重复通知不重复入账。
        public static void Confirm(string manage,string lot,string orderNo,string gatewayTxn,decimal received,string resultCode)
        {
            using(var ops=new SqlConnection(manage)){
                ops.Open();
                using(var tx=ops.BeginTransaction(IsolationLevel.Serializable)){
                    var order=LotDatabase.Row(ops,tx,"SELECT LotCode,MerchantKey,Amount,PayStatus FROM PP_PayOrder WITH (UPDLOCK) WHERE OrderNo=@v0",orderNo);
                    if(order==null||(string)order["LotCode"]!=lot)throw new OrderException("订单不存在");
                    LotDatabase.Exec(ops,tx,"INSERT INTO PP_Callback(EventId,OrderNo,Verified,ResultCode) VALUES (@v0,@v1,1,@v2)",Guid.NewGuid().ToString("N"),orderNo,resultCode);
                    if((string)order["PayStatus"]=="pending"){
                        if((decimal)order["Amount"]!=received)throw new OrderException("付款金额与订单不符");
                        LotDatabase.Exec(ops,tx,"INSERT INTO PP_Payment(LotCode,MerchantKey,OrderNo,GatewayTxn,ReceivedAmount) VALUES (@v0,@v1,@v2,@v3,@v4)",lot,order["MerchantKey"],orderNo,gatewayTxn,received);
                        LotDatabase.Exec(ops,tx,"UPDATE PP_PayOrder SET PayStatus='paid',PaidAt=GETDATE() WHERE OrderNo=@v0",orderNo);
                    }
                    tx.Commit();
                }
            }
            Post(manage,orderNo);
        }

        // 车场入账：已支付、未入账的订单写车场库；成功记 posted，失败记 failed（可再次调用重试）。
        public static bool Post(string manage,string orderNo)
        {
            Dictionary<string,object> order;
            using(var ops=new SqlConnection(manage)){
                ops.Open();
                order=LotDatabase.Row(ops,null,@"SELECT o.LotCode,o.BizType,o.Wallet,o.PayStatus,o.PostingStatus,p.GatewayTxn
                    FROM PP_PayOrder o LEFT JOIN PP_Payment p ON p.OrderNo=o.OrderNo WHERE o.OrderNo=@v0",orderNo);
            }
            if(order==null||(string)order["PayStatus"]!="paid")return false;
            if((string)order["PostingStatus"]=="posted")return true;
            string status="posted";
            try{
                using(var lot=LotDatabase.Open(manage,(string)order["LotCode"]))
                using(var tx=lot.BeginTransaction(IsolationLevel.ReadCommitted)){
                    PostToLot(lot,tx,orderNo,(string)order["BizType"],(string)order["Wallet"],(string)order["GatewayTxn"]);
                    tx.Commit();
                }
            }catch(Exception e){
                // 已付款的订单不能因入账异常而报错给用户：记为 failed，由运营端核对后重试。
                Trace.TraceError("车场入账失败 "+orderNo+"："+e.Message);
                status="failed";
            }
            using(var ops=new SqlConnection(manage)){
                ops.Open();
                LotDatabase.Exec(ops,null,"UPDATE PP_PayOrder SET PostingStatus=@v1,PostedAt=CASE WHEN @v1='posted' THEN GETDATE() ELSE PostedAt END WHERE OrderNo=@v0",orderNo,status);
            }
            return status=="posted";
        }

        static void PostToLot(SqlConnection lot,SqlTransaction tx,string orderNo,string bizType,string wallet,string tranid)
        {
            // 与旧过程一致：只把待支付（-10）的订单改为已支付（10）；已是 10 说明此前已入账，直接返回。
            if(LotDatabase.Exec(lot,tx,"UPDATE M_Order SET IsSet=10 WHERE OrderNo=@v0 AND IsSet=-10",orderNo)==0){
                var set=LotDatabase.Scalar(lot,tx,"SELECT IsSet FROM M_Order WHERE OrderNo=@v0",orderNo);
                if(set!=null&&Convert.ToInt32(set)==10)return;
                throw new OrderException("车场库中没有该订单");
            }
            var o=LotDatabase.Row(lot,tx,"SELECT ChePaiHao,CardNo,PayMoney,nowtime,f_YouHuiJinE,t_YouHuiShiJian,YueFen FROM M_Order WHERE OrderNo=@v0",orderNo);
            var cardNo=long.Parse(Convert.ToString(o["CardNo"]),CultureInfo.InvariantCulture);
            var method=wallet=="alipay"?"支付宝online":"微信online";
            bool exists=Convert.ToInt32(LotDatabase.Scalar(lot,tx,"SELECT COUNT(*) FROM BB_YiDongZhiFu WHERE s_BeiZhu=@v0",orderNo))>0;
            if(bizType=="monthly"){
                // Order_Chong：有效期从原失效日起顺延 YueFen 个月，写月卡流水。
                int months=Convert.ToInt32(o["YueFen"]);
                var oldEnd=LotDatabase.Scalar(lot,tx,"SELECT ISNULL(ENDDATE,GETDATE()) FROM M_CARD WHERE ID_SN=@v0",cardNo);
                if(oldEnd==null)throw new OrderException("车场库中没有该月卡");
                var note=DateTime.Now.ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture)+"支付"+months+"个月月租"+Convert.ToDecimal(o["PayMoney"]).ToString("0.##",CultureInfo.InvariantCulture);
                LotDatabase.Exec(lot,tx,"UPDATE M_CARD SET ENDDATE=DATEADD(month,@v1,ENDDATE),NOTES=@v2 WHERE ID_SN=@v0",cardNo,months,note.Length>60?note.Substring(0,60):note);
                var newEnd=LotDatabase.Scalar(lot,tx,"SELECT ENDDATE FROM M_CARD WHERE ID_SN=@v0",cardNo);
                if(!exists)LotDatabase.Exec(lot,tx,@"INSERT INTO BB_YiDongZhiFu(ID_SUB2,s_ChePai,s_KaLeiXing,t_KaiShiShiJian,t_JieSuanShiJian,s_ShouFeiBiaoZhun,s_ShouFeiFangShi,f_JinE,caozuoshijian,s_ShuoMing,s_BeiZhu)
                    VALUES (@v0,@v1,'月卡',@v2,@v3,'月租',@v4,@v5,GETDATE(),@v6,@v7)",
                    SubId(cardNo),o["ChePaiHao"],oldEnd,newEnd,method,o["PayMoney"],tranid,orderNo);
                return;
            }
            // Proc_Order_ChePai：在场（IO=1）改为已付（IO=3），已付超时（IO=3）只更新支付时间；LASTDATE 记为计费时间，供岗亭按离场时限放行。
            var card=LotDatabase.Row(lot,tx,"SELECT TOP 1 LASTDATE,IO,ID_SUB1,ID_FEE,INNTIME FROM M_CARD WHERE ID_SN=@v0 ORDER BY INNTIME DESC",cardNo);
            if(card==null)throw new OrderException("车场库中没有该停车卡");
            int io=Convert.ToInt32(card["IO"]);
            if(io!=1&&io!=3)throw new OrderException("车辆已不在场（IO="+io+"），需人工核对");
            var feeName=LotDatabase.Scalar(lot,tx,"SELECT NAME FROM M_FEE WHERE ID_SN=@v0",card["ID_FEE"]);
            var paidAt=DateTime.Parse(Convert.ToString(o["nowtime"]),CultureInfo.InvariantCulture);
            LotDatabase.Exec(lot,tx,"UPDATE M_CARD SET IO=3,LASTDATE=@v1,FREEMONEY=0,FREETIME=0 WHERE ID_SN=@v0 AND DUTY=0",cardNo,paidAt);
            if(!exists)LotDatabase.Exec(lot,tx,@"INSERT INTO BB_YiDongZhiFu(ID_SUB1,ID_SUB2,s_ChePai,s_KaLeiXing,t_KaiShiShiJian,t_JieSuanShiJian,s_ShouFeiBiaoZhun,s_ShouFeiFangShi,f_JinE,f_YouHuiJinE,t_YouHuiShiJian,f_ChuZhiJinE,s_ShuoMing,s_BeiZhu)
                VALUES (@v0,@v1,@v2,'时租卡',@v3,@v4,@v5,@v6,@v7,@v8,@v9,0,@v10,@v11)",
                card["ID_SUB1"],SubId(cardNo),o["ChePaiHao"],io==3?card["LASTDATE"]:card["INNTIME"],paidAt,feeName,method,o["PayMoney"],
                o["f_YouHuiJinE"],Convert.ToInt32(Convert.ToDecimal(o["t_YouHuiShiJian"]??0m)),tranid,orderNo);
        }

        // 旧过程把卡号写入 ID_SUB2（int）。
        static object SubId(long card){ return card<=int.MaxValue?(object)(int)card:null; }

        public static decimal? Amount(string manage,string lotCode,string orderNo)
        {
            using(var ops=new SqlConnection(manage)){
                ops.Open();
                var v=LotDatabase.Scalar(ops,null,"SELECT Amount FROM PP_PayOrder WHERE OrderNo=@v0 AND LotCode=@v1",orderNo,lotCode);
                return v==null?(decimal?)null:Convert.ToDecimal(v);
            }
        }

        // 页面查询订单结果。只返回属于本车场的订单。
        public static object Status(string manage,string lotCode,string orderNo)
        {
            using(var ops=new SqlConnection(manage)){
                ops.Open();
                var o=LotDatabase.Row(ops,null,@"SELECT o.OrderNo,o.LotCode,o.BizType,o.Amount,o.PayStatus,o.PostingStatus,o.Wallet,o.SourceRef,o.MonthCount,o.CreatedAt,o.PaidAt
                    FROM PP_PayOrder o WHERE o.OrderNo=@v0 AND o.LotCode=@v1",orderNo,lotCode);
                if(o==null)return null;
                Func<object,string> f=v=>v is DateTime?((DateTime)v).ToString("yyyy-MM-dd HH:mm:ss"):null;
                return new{orderNo=o["OrderNo"],bizType=o["BizType"],amount=o["Amount"],payStatus=o["PayStatus"],postingStatus=o["PostingStatus"],
                    wallet=o["Wallet"],source=o["SourceRef"],months=o["MonthCount"],createdAt=f(o["CreatedAt"]),paidAt=f(o["PaidAt"])};
            }
        }
    }
}
