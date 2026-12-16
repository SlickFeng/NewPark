using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace ParkPay
{
    // 查询结果。金额全部由服务器按车场库实时计算，下单时会重新计算，不采用浏览器传回的金额。
    public sealed class ParkingQuote
    {
        // parking：临停缴费；monthly：月卡续费；none：无需或无法在线缴费（Message 说明原因）。
        public string Kind,Message,Plate,CardNo,Site,Notes,FeeName;
        public int CardType,IO,ExitMinutes;
        public DateTime Now;
        public DateTime? Start,LastPaid,MonthlyEnd;
        public decimal Amount,Discount,DiscountMinutes,MonthlyFee;
        public bool Second;
        public int Minutes{get{return Start.HasValue?Math.Max(0,(int)(Now-Start.Value).TotalMinutes):0;}}

        public static ParkingQuote None(string message,string plate=null){ return new ParkingQuote{Kind="none",Message=message,Plate=plate,Now=DateTime.Now}; }

        public decimal MonthlyAmount(int months){ return MonthlyFee*months; }
    }

    // 旧系统 PayController.chepaihao / card 的查询逻辑：按车牌或卡号找 M_CARD（DUTY=0），按卡类型分流，
    // 临停卡（ID_TYPE 0、3、7）在场（IO 1 进场、3 已付超时）时按 M_FEE 计费；月卡（ID_TYPE 1 且有月费）续费。
    public static class Parking
    {
        delegate decimal FeeFunc<TCard,TFee>(TCard card,TFee fee,DateTime now,out decimal discount,out decimal minutes,out DateTime start);
        sealed class Engine<TCard,TFee> where TCard:new() where TFee:new()
        {
            readonly FeeFunc<TCard,TFee> run;
            public Engine(FeeFunc<TCard,TFee> run){this.run=run;}
            public decimal Fee(Dictionary<string,object> card,Dictionary<string,object> fee,DateTime now,out decimal discount,out decimal minutes,out DateTime start)
            {
                return run(LotDatabase.Fill<TCard>(card),LotDatabase.Fill<TFee>(fee),now,out discount,out minutes,out start);
            }
        }
        // 计费版本：dong（东雅轩、荔塘，默认）、hui（汇美）、xie（协晟大厦）。由运营端参数 billing/FeeEngine 指定。
        static decimal Fee(string engine,Dictionary<string,object> card,Dictionary<string,object> fee,DateTime now,out decimal discount,out decimal minutes,out DateTime start)
        {
            switch(engine){
                case "hui": return new Engine<LegacyFees.Hui.M_Card,LegacyFees.Hui.M_FEE>(new LegacyFees.Hui.Fees().getFee).Fee(card,fee,now,out discount,out minutes,out start);
                case "xie": return new Engine<LegacyFees.Xie.M_Card,LegacyFees.Xie.M_FEE>(new LegacyFees.Xie.Fees().getFee).Fee(card,fee,now,out discount,out minutes,out start);
                default: return new Engine<LegacyFees.Dong.M_Card,LegacyFees.Dong.M_FEE>(new LegacyFees.Dong.Fees().getFee).Fee(card,fee,now,out discount,out minutes,out start);
            }
        }

        static readonly Regex PlatePattern=new Regex(@"\A[一-龥][A-Z][A-Z0-9]{4,5}[A-Z0-9一-龥]\z");
        public static string NormalizePlate(string plate)
        {
            var value=(plate??"").Trim().ToUpperInvariant();
            return PlatePattern.IsMatch(value)?value:null;
        }
        public static string NormalizeCard(string card)
        {
            var value=(card??"").Trim();
            long number;
            return value.Length>0&&value.Length<=18&&value.All(char.IsDigit)&&long.TryParse(value,out number)?number.ToString(CultureInfo.InvariantCulture):null;
        }

        public static Dictionary<string,object> FindCard(SqlConnection db,SqlTransaction tx,string plate,string card)
        {
            return plate!=null
                ?LotDatabase.Row(db,tx,"SELECT TOP 1 * FROM M_CARD WHERE LICENCE=@v0 AND DUTY=0 ORDER BY INNTIME DESC",plate)
                :LotDatabase.Row(db,tx,"SELECT TOP 1 * FROM M_CARD WHERE ID_SN=@v0 AND DUTY=0",long.Parse(card,CultureInfo.InvariantCulture));
        }

        static DateTime? Date(object v){ return v is DateTime?(DateTime?)v:null; }
        static decimal Money(object v){ return v==null?0m:Math.Round(Convert.ToDecimal(v,CultureInfo.InvariantCulture),2); }
        static string Text(object v){ var s=v==null?null:Convert.ToString(v,CultureInfo.InvariantCulture).Trim(); return string.IsNullOrEmpty(s)?null:s; }

        public static ParkingQuote Quote(SqlConnection db,LotSite site,string engine,string plate,string card,DateTime now)
        {
            var row=FindCard(db,null,plate,card);
            if(row==null)return ParkingQuote.None(plate!=null?"未查到该车辆的停车记录，请核对车牌号码；如为临时卡，可改用卡号查询":"未查到该停车卡，请核对卡号",plate);
            var q=new ParkingQuote{
                Now=now,Plate=Text(row["LICENCE"])??plate,CardNo=Text(row["ID_SN"]),Site=Text(row["SITE"]),
                CardType=Convert.ToInt32(row["ID_TYPE"]),IO=Convert.ToInt32(row["IO"]),LastPaid=Date(row["LASTDATE"])
            };
            var fee=LotDatabase.Row(db,null,"SELECT * FROM M_FEE WHERE ID_SN=@v0",row["ID_FEE"]);
            if(fee!=null){ q.Notes=Text(fee["tshuoming"]); q.FeeName=Text(fee["NAME"]); int exit; if(int.TryParse(Text(fee["Tfangxing"]),out exit))q.ExitMinutes=exit; }
            var monthlyFee=Money(row["YUJIAOYUEFEI"]);
            if(q.CardType==1){
                q.MonthlyEnd=Date(row["ENDDATE"]); q.MonthlyFee=monthlyFee;
                if(monthlyFee>0){
                    if(!site.MonthlyEnabled)return Message(q,"本场暂未开通线上月卡续费，请到岗亭办理");
                    if(q.MonthlyEnd==null)return Message(q,"月卡有效期未设置，请到岗亭办理续费");
                    q.Kind="monthly";
                    return q;
                }
                return Message(q,q.MonthlyEnd>=now?"月卡车辆，有效期至 "+q.MonthlyEnd.Value.ToString("yyyy-MM-dd")+"，无需缴费":"月卡已过期，请到岗亭办理续费");
            }
            if(q.CardType==5)return Message(q,"储值卡请到岗亭充值");
            if(q.CardType!=0&&q.CardType!=3&&q.CardType!=7)return Message(q,"该卡类型不支持在线缴费，请到岗亭处理");
            if(q.IO!=1&&q.IO!=3)return Message(q,"该车辆当前不在场内，无需缴费");
            if(fee==null)return Message(q,"本场未设置该车辆的收费标准，请到岗亭缴费");
            decimal discount,minutes; DateTime start;
            q.Amount=Math.Round(Fee(engine,row,fee,now,out discount,out minutes,out start),2);
            q.Discount=discount; q.DiscountMinutes=minutes; q.Start=start; q.Second=q.IO==3;
            q.Kind="parking";
            return q;
        }

        static ParkingQuote Message(ParkingQuote q,string message){ q.Kind="none"; q.Message=message; return q; }

        // 页面用的数据：只含本次缴费需要展示的字段。
        public static object View(ParkingQuote q)
        {
            Func<DateTime?,string> f=d=>d.HasValue?d.Value.ToString("yyyy-MM-dd HH:mm"):null;
            return new{
                kind=q.Kind,message=q.Message,plate=q.Plate,cardNo=q.CardNo,site=q.Site,notes=q.Notes,
                start=f(q.Start),now=f(q.Now),minutes=q.Minutes,second=q.Second,lastPaid=q.Second?f(q.LastPaid):null,
                amount=q.Amount,discount=q.Discount,exitMinutes=q.ExitMinutes,discountMinutes=q.DiscountMinutes,
                monthlyFee=q.MonthlyFee,monthlyEnd=q.MonthlyEnd.HasValue?q.MonthlyEnd.Value.ToString("yyyy-MM-dd"):null,
                monthlyExpired=q.MonthlyEnd.HasValue&&q.MonthlyEnd<q.Now,
                terms=q.Kind=="monthly"?Enumerable.Range(1,12).Select(m=>new{months=m,amount=q.MonthlyAmount(m),through=q.MonthlyEnd.Value.AddMonths(m).ToString("yyyy-MM-dd")}).ToArray():null
            };
        }
    }
}
