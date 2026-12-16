using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace ParkPay.Management
{
    // 运营概览统计与停车场详情汇总。只读，数据范围与列表接口相同（Scope）。
    public sealed partial class AdminController
    {
        const string PaidStatus="t.PayStatus IN ('paid','refunded','partial')";

        // 按日、按停车场统计平台订单。默认最近 30 天，最长 366 天。
        ActionResult Stats(Store db,string user)
        {
            var q=Request.QueryString;
            DateTime end=string.IsNullOrEmpty(q["end"])?DateTime.Today:Day(q["end"]);
            DateTime start=string.IsNullOrEmpty(q["start"])?end.AddDays(-29):Day(q["start"]);
            if(start>end)throw new InputError("结束日期不能早于开始日期");
            if((end-start).TotalDays>366)throw new InputError("统计区间不能超过一年");
            var values=new List<object>{user,start,end.AddDays(1)};
            string where=" WHERE t.LotCode IN ("+Scope("@v0")+") AND t.CreatedAt>=@v1 AND t.CreatedAt<@v2";
            if(!string.IsNullOrEmpty(q["lot"])){values.Add(q["lot"]);where+=" AND t.LotCode=@v3";}
            var args=values.ToArray();
            var days=db.Rows(@"SELECT CONVERT(char(10),t.CreatedAt,120) AS StatDay,COUNT(*) AS Orders,
                SUM(CASE WHEN "+PaidStatus+@" THEN 1 ELSE 0 END) AS PaidCount,
                SUM(CASE WHEN "+PaidStatus+@" THEN t.Amount ELSE 0 END) AS PaidAmount
                FROM PP_PayOrder t"+where+" GROUP BY CONVERT(char(10),t.CreatedAt,120) ORDER BY StatDay",args);
            var lots=db.Rows(@"SELECT t.LotCode,COUNT(*) AS Orders,
                SUM(CASE WHEN "+PaidStatus+@" THEN 1 ELSE 0 END) AS PaidCount,
                SUM(CASE WHEN "+PaidStatus+@" THEN t.Amount ELSE 0 END) AS PaidAmount,
                SUM(CASE WHEN t.BizType='monthly' AND "+PaidStatus+@" THEN t.Amount ELSE 0 END) AS MonthlyAmount,
                SUM(CASE WHEN "+PaidStatus+@" AND t.PostingStatus='failed' THEN 1 ELSE 0 END) AS PostingFailed
                FROM PP_PayOrder t"+where+" GROUP BY t.LotCode",args);
            var refunds=db.Rows(@"SELECT t.LotCode,SUM(r.Amount) AS RefundAmount FROM PP_Refund r JOIN PP_PayOrder t ON t.OrderNo=r.OrderNo"
                +where+" AND r.RefundStatus='success' GROUP BY t.LotCode",args);
            var invoices=db.Rows(@"SELECT t.LotCode,COUNT(*) AS Invoices FROM PP_Invoice i JOIN PP_PayOrder t ON t.OrderNo=i.OrderNo"
                +where+" AND i.InvoiceStatus='issued' GROUP BY t.LotCode",args);
            foreach(var row in lots){
                var code=row["LotCode"];
                var refund=refunds.FirstOrDefault(r=>object.Equals(r["LotCode"],code));
                var invoice=invoices.FirstOrDefault(r=>object.Equals(r["LotCode"],code));
                row["RefundAmount"]=refund==null?0m:refund["RefundAmount"];
                row["Invoices"]=invoice==null?0:invoice["Invoices"];
            }
            // 已同步的旧系统记录，按车场、类型汇总；脚本 005 未执行时为 null。
            List<Dictionary<string,object>> legacy=null;
            try{
                legacy=db.Rows(@"SELECT t.LotCode,t.Kind,COUNT(*) AS Records,SUM(t.Amount) AS Amount FROM PP_LegacyRecord t
                    WHERE t.LotCode IN ("+Scope("@v0")+") AND t.OccurredAt>=@v1 AND t.OccurredAt<@v2"+(values.Count>3?" AND t.LotCode=@v3":"")+" GROUP BY t.LotCode,t.Kind",args);
            }catch(System.Data.Common.DbException e){ if(!MissingTable(e))throw; }
            return Json(new {start=start.ToString("yyyy-MM-dd"),end=end.ToString("yyyy-MM-dd"),days,lots,legacy},JsonRequestBehavior.AllowGet);
        }

        // 单个停车场的配置汇总（仅平台运营）：域名、商户、支付路由、开票企业、广告位、负责人及近 30 天订单。
        ActionResult LotDetail(Store db,string user)
        {
            var code=Request.QueryString["code"]??"";
            var lot=db.Rows(@"SELECT t.LotCode,t.DisplayName,t.City,t.AddressText,t.ServicePhone,t.GraceMinutes,t.DatabaseType,
                CASE WHEN t.ConnectionCipher IS NULL THEN 0 ELSE 1 END AS Sealed,
                t.DirectEnabled,t.AdsEnabled,t.CardEnabled,t.MonthlyEnabled,t.Enabled
                FROM PP_Lot t WHERE t.LotCode=@v1 AND t.LotCode IN ("+Scope("@v0")+")",user,code).SingleOrDefault();
            if(lot==null)return Fail(404,"停车场不存在或无权限");
            // 连接来源：加密保存在运营库，或写在服务器 connectionStrings.config（PARK_DB_ 加车场编码）。只返回是否已配置，不返回连接内容。
            lot["Connection"]=Convert.ToInt32(lot["Sealed"])==1?"sealed":string.IsNullOrWhiteSpace(ParkConnections.Get("PARK_DB_"+code))?"missing":"server";
            Func<string,List<Dictionary<string,object>>> list=sql=>db.Rows(sql,code);
            var since=DateTime.Today.AddDays(-29);
            var recent=db.Rows(@"SELECT COUNT(*) AS Orders,SUM(CASE WHEN "+PaidStatus+@" THEN 1 ELSE 0 END) AS PaidCount,
                SUM(CASE WHEN "+PaidStatus+@" THEN t.Amount ELSE 0 END) AS PaidAmount,
                SUM(CASE WHEN "+PaidStatus+@" AND t.PostingStatus='failed' THEN 1 ELSE 0 END) AS PostingFailed
                FROM PP_PayOrder t WHERE t.LotCode=@v0 AND t.CreatedAt>=@v1",code,since)[0];
            var merchants=list("SELECT m.MerchantKey,m.ChannelCode,c.DisplayName AS ChannelName,m.MerchantNo,m.Enabled FROM PP_Merchant m LEFT JOIN PP_Channel c ON c.ChannelCode=m.ChannelCode WHERE m.LotCode=@v0 ORDER BY m.Enabled DESC,m.MerchantKey");
            foreach(var m in merchants)m["ParamStatus"]=ParamStatus(db,code,"merchant:"+m["MerchantKey"],"channel:"+m["ChannelCode"]);
            var issuers=list("SELECT SellerName,TaxNo,ProviderCode,Enabled FROM PP_InvoiceProfile WHERE LotCode=@v0");
            foreach(var i in issuers)i["ParamStatus"]=ParamStatus(db,code,"invoice","invoice:"+i["ProviderCode"]);
            return Json(new {
                lot,recent,legacy=LegacyStatus(db,code),merchants,issuers,
                domains=list("SELECT HostName,Enabled FROM PP_LotDomain WHERE LotCode=@v0 ORDER BY HostName"),
                routes=list(@"SELECT r.Wallet,r.MerchantKey,m.Enabled,c.DisplayName AS ChannelName FROM PP_PayRoute r
                    LEFT JOIN PP_Merchant m ON m.LotCode=r.LotCode AND m.MerchantKey=r.MerchantKey LEFT JOIN PP_Channel c ON c.ChannelCode=m.ChannelCode WHERE r.LotCode=@v0 ORDER BY r.Wallet"),
                slots=list("SELECT Placement,NetworkCode,UnitCode,Enabled FROM PP_AdSlot WHERE LotCode=@v0 ORDER BY Placement"),
                accounts=list("SELECT AccountName,DisplayName,Enabled FROM PP_Account WHERE LotCode=@v0 AND AccountRole='manager' ORDER BY AccountName")
            },JsonRequestBehavior.AllowGet);
        }
    }
}
