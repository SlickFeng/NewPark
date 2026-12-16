using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;

namespace ParkPay.Management
{
    public sealed partial class AdminController
    {
        // Only these identifiers can be interpolated into SQL.
        sealed class Module
        {
            public string Table,Time,Source;
            public string[] Columns,Keys;
            public bool Write,Global,Admin;
            public Module(string table,string columns,string keys,bool write=false,bool admin=false,string time=null,bool joined=false,string source=null)
            {
                Table="PP_"+table;
                Columns=columns.Split(' '); Keys=keys.Split(' ');
                Write=write; Admin=write||admin; Time=time;
                Global=!Columns.Contains("LotCode");
                Source=source!=null?"("+source+") t":joined?"(SELECT r.*,p.LotCode FROM "+Table+" r JOIN PP_PayOrder p ON p.OrderNo=r.OrderNo) t":Table+" t";
            }
        }
        // 订单、支付流水、发票流水：缴费端产生的平台记录与从车场库同步的旧系统记录合并显示，Origin 区分来源。
        // 同一订单号（或发票号）已有平台记录时不再显示同步副本，避免缴费端写入车场库后重复。
        const string OrderSource=@"SELECT 'platform' AS Origin,o.OrderNo,o.LotCode,o.BizType,o.Amount,o.PayStatus,o.PostingStatus,o.Wallet,o.CreatedAt,o.MerchantKey,o.MonthCount,o.PaidAt,o.PostedAt,
                CAST(o.SourceRef AS NVARCHAR(80)) AS SourceRef,
                -- 缴费端写入“车牌 卡号 N”，车牌取空格前部分
                CAST(CASE WHEN CHARINDEX(N' 卡号 ',o.SourceRef)>1 THEN LEFT(o.SourceRef,CHARINDEX(N' 卡号 ',o.SourceRef)-1) END AS NVARCHAR(64)) AS Plate
            FROM PP_PayOrder o
            UNION ALL
            SELECT 'legacy',CAST(l.OrderNo AS VARCHAR(64)),l.LotCode,
                CASE l.OrderType WHEN 'pay' THEN 'parking' WHEN 'chong' THEN 'monthly' WHEN 'chongzhi' THEN 'balance' ELSE l.OrderType END,
                l.Amount,CASE WHEN l.LegacyStatus=10 THEN 'paid' ELSE 'pending' END,CASE WHEN l.LegacyStatus=10 THEN 'posted' ELSE CAST(NULL AS VARCHAR(16)) END,
                CAST(NULL AS VARCHAR(12)),l.CreatedAt,CAST(NULL AS VARCHAR(32)),l.Months,CAST(NULL AS DATETIME),CAST(NULL AS DATETIME),CAST(l.CardNo AS NVARCHAR(80)),l.Plate
            FROM PP_LegacyOrder l WHERE NOT EXISTS (SELECT 1 FROM PP_PayOrder p WHERE p.OrderNo=l.OrderNo)";
        const string PaymentSource=@"SELECT 'platform' AS Origin,p.OrderNo,p.LotCode,p.ReceivedAmount,CAST(NULL AS DECIMAL(19,2)) AS Discount,CAST(p.GatewayTxn AS NVARCHAR(100)) AS GatewayTxn,
                p.MerchantKey,p.ConfirmedAt,CAST(NULL AS NVARCHAR(64)) AS Plate,CAST(NULL AS NVARCHAR(40)) AS Method,CAST(NULL AS BIGINT) AS SourceId
            FROM PP_Payment p
            UNION ALL
            SELECT 'legacy',CAST(r.OrderNo AS VARCHAR(64)),r.LotCode,r.Amount,r.Discount,CAST(r.Note AS NVARCHAR(100)),CAST(NULL AS VARCHAR(32)),r.OccurredAt,r.Plate,r.Method,r.SourceId
            FROM PP_LegacyRecord r WHERE r.Kind='pay' AND (r.OrderNo IS NULL OR NOT EXISTS (SELECT 1 FROM PP_Payment p WHERE p.OrderNo=r.OrderNo))";
        const string InvoiceSource=@"SELECT 'platform' AS Origin,r.OrderNo,p.LotCode,CAST(r.InvoiceNo AS NVARCHAR(64)) AS InvoiceNo,r.Amount,r.InvoiceStatus,r.CreatedAt,r.IssuedAt,r.RequestNo,
                CAST(NULL AS NVARCHAR(64)) AS Plate,CAST(NULL AS NVARCHAR(100)) AS BuyerName,CAST(NULL AS NVARCHAR(40)) AS BuyerTaxNo,CAST(NULL AS BIGINT) AS SourceId
            FROM PP_Invoice r JOIN PP_PayOrder p ON p.OrderNo=r.OrderNo
            UNION ALL
            SELECT 'legacy',CAST(l.OrderNo AS VARCHAR(64)),l.LotCode,l.InvoiceNo,l.Amount,'issued',l.OccurredAt,l.OccurredAt,CAST(NULL AS VARCHAR(64)),l.Plate,l.BuyerName,l.BuyerTaxNo,l.SourceId
            FROM PP_LegacyRecord l WHERE l.Kind='invoice' AND (l.InvoiceNo IS NULL OR NOT EXISTS (SELECT 1 FROM PP_Invoice i WHERE i.InvoiceNo=l.InvoiceNo))";
        static readonly Dictionary<string,Module> Modules=new Dictionary<string,Module>{
            {"lots",new Module("Lot","LotCode DisplayName DatabaseType DatabaseRef DirectEnabled AdsEnabled CardEnabled MonthlyEnabled Enabled City ServicePhone GraceMinutes AddressText","LotCode",true)},
            {"domains",new Module("LotDomain","LotCode HostName Enabled","LotCode HostName",true)},
            {"accounts",new Module("Account","AccountName DisplayName LotCode AccountRole Enabled","AccountName",true)},
            {"grants",new Module("Account","LotCode AccountName DisplayName Enabled","AccountName",admin:true)},
            {"channels",new Module("Channel","ChannelCode DisplayName","ChannelCode",true)},
            {"merchants",new Module("Merchant","LotCode MerchantKey ChannelCode MerchantNo TerminalNo Enabled","LotCode MerchantKey",true)},
            {"routes",new Module("PayRoute","LotCode Wallet MerchantKey","LotCode Wallet",true)},
            {"orders",new Module("PayOrder","OrderNo LotCode Origin BizType Amount PayStatus PostingStatus Plate Wallet CreatedAt MerchantKey MonthCount PaidAt PostedAt SourceRef","Origin OrderNo",time:"CreatedAt",source:OrderSource)},
            {"payments",new Module("Payment","OrderNo LotCode Origin ReceivedAmount GatewayTxn Plate Method ConfirmedAt Discount MerchantKey SourceId","Origin LotCode OrderNo SourceId",time:"ConfirmedAt",source:PaymentSource)},
            {"cards",new Module("LegacyRecord","LotCode OccurredAt Plate CardNo Amount StartAt EndAt Note SourceId","LotCode SourceId",time:"OccurredAt",source:"SELECT * FROM PP_LegacyRecord WHERE Kind='card'")},
            {"callbacks",new Module("Callback","OrderNo LotCode Verified ResultCode ReceivedAt EventId","EventId",admin:true,time:"ReceivedAt",joined:true)},
            {"refunds",new Module("Refund","RefundNo OrderNo LotCode Amount RefundStatus CreatedAt","RefundNo",time:"CreatedAt",joined:true)},
            {"issuers",new Module("InvoiceProfile","LotCode SellerName TaxNo ProviderCode Enabled","LotCode",true)},
            {"invoices",new Module("Invoice","InvoiceNo LotCode Origin OrderNo Amount InvoiceStatus Plate BuyerName CreatedAt BuyerTaxNo IssuedAt RequestNo SourceId","Origin LotCode OrderNo SourceId",time:"CreatedAt",source:InvoiceSource)},
            {"slots",new Module("AdSlot","LotCode Placement NetworkCode UnitCode Enabled","LotCode Placement",true)},
            {"income",new Module("AdDaily","LotCode Placement StatDay Impressions Clicks Revenue","LotCode Placement StatDay",true,time:"StatDay")},
            {"legacy",new Module("LegacySyncLog","FinishedAt LotCode Kind Scanned Added Updated LastSourceId LastError AccountName FullScan StartedAt","RunId Kind",time:"FinishedAt")},
            {"audit",new Module("Audit","CreatedAt AccountName ActionCode LotCode TargetRef EventId","EventId",admin:true,time:"CreatedAt")}
        };

        // 角色可打开的页面：平台运营全部可见；停车场负责人只看本场交易、开票及历史流水（只读）。
        // 接口按同一规则校验（Module.Admin），菜单与接口权限保持一致。
        static string[] PagesFor(bool admin){
            var pages=new List<string>{"home"};
            pages.AddRange(Modules.Where(m=>admin||!m.Value.Admin).Select(m=>m.Key));
            pages.Add("password");
            if(admin){pages.Add("roles");pages.Add("lot");}
            return pages.ToArray();
        }
        sealed class Store
        {
            readonly DbConnection db;
            readonly DbTransaction transaction;
            public Store(DbConnection db,DbTransaction transaction){this.db=db;this.transaction=transaction;}
            DbCommand Command(string sql,object[] values)
            {
                var cmd=db.CreateCommand(); cmd.Transaction=transaction; cmd.CommandText=sql;
                foreach(var value in values){
                    var p=cmd.CreateParameter();p.ParameterName="@v"+cmd.Parameters.Count;
                    p.Value=value??DBNull.Value;cmd.Parameters.Add(p);
                }
                return cmd;
            }
            public int Exec(string sql,params object[] values){
                using(var cmd=Command(sql,values)) return cmd.ExecuteNonQuery();
            }
            public object Scalar(string sql,params object[] values){
                using(var cmd=Command(sql,values)) return cmd.ExecuteScalar();
            }
            public List<Dictionary<string,object>> Rows(string sql,params object[] values){
                var rows=new List<Dictionary<string,object>>();
                using(var cmd=Command(sql,values))
                using(var reader=cmd.ExecuteReader())
                while(reader.Read()){
                    var row=new Dictionary<string,object>();
                    for(int i=0;i<reader.FieldCount;i++){
                        var name=reader.GetName(i);
                        if(name=="RowNum")continue;
                        object v=reader.IsDBNull(i)?null:reader[i];
                        if(v is DateTime)v=((DateTime)v).ToString(name=="StatDay"?"yyyy-MM-dd":"yyyy-MM-dd HH:mm:ss");
                        row[name]=v;
                    }
                    rows.Add(row);
                }
                return rows;
            }
        }
        ActionResult Fail(int status,string message){
            Response.StatusCode=status;return Json(new {message},JsonRequestBehavior.AllowGet);
        }
        [AcceptVerbs(HttpVerbs.Get | HttpVerbs.Post)]
        public ActionResult Operations(string module)
        {
            var user=Actor();
            if(string.IsNullOrEmpty(user))return Fail(401,"请登录");
            var post=Request.HttpMethod=="POST";
            if(post && (Request.Headers["X-ParkPay"]!="manage" || Request.Headers["Sec-Fetch-Site"]=="cross-site"))
                return Fail(403,"请求来源无效");
            var connection=ParkConnections.Get("PARK_MANAGE_DB");
            if(string.IsNullOrWhiteSpace(connection))return Fail(503,"未配置运营数据库");
            try{
                using(var db=Connect(connection)){
                    db.Open();
                    using(var tx=post&&module!="connection"&&module!="sync"?db.BeginTransaction(IsolationLevel.Serializable):null){
                        var store=new Store(db,tx);
                        var person=store.Rows("SELECT AccountRole,DisplayName FROM PP_Account WHERE AccountName=@v0 AND Enabled=1",user).SingleOrDefault();
                        if(person==null)return Fail(403,"账号未启用");
                        bool admin=(string)person["AccountRole"]=="operator";
                        if(module=="connection"&&post){
                            if(!admin)return Fail(403,"仅平台运营可查看或测试连接");
                            return Probe(store,user);
                        }
                        if(module=="session" && !post){
                            var lots=store.Rows(@"SELECT l.LotCode,l.DisplayName,l.Enabled FROM PP_Lot l
                                WHERE l.LotCode IN ("+Scope("@v0")+") "+(admin?"":" AND l.Enabled=1")+" ORDER BY l.LotCode",user);
                            return Json(new {user,admin,name=person["DisplayName"],lots,
                                menus=PagesFor(admin),
                                roles=admin?new Dictionary<string,string[]>{{"operator",PagesFor(true)},{"manager",PagesFor(false)}}:null,
                                channels=admin?store.Rows("SELECT ChannelCode,DisplayName FROM PP_Channel ORDER BY ChannelCode"):null,
                                merchants=admin?store.Rows("SELECT t.LotCode,t.MerchantKey,t.ChannelCode,t.Enabled FROM PP_Merchant t JOIN PP_LotGrant g ON g.LotCode=t.LotCode WHERE g.AccountName=@v0",user):null
                            },JsonRequestBehavior.AllowGet);
                        }
                        if(!admin && !string.IsNullOrEmpty(Request.QueryString["lot"]) && !object.Equals(store.Scalar("SELECT LotCode FROM PP_Account WHERE AccountName=@v0",user),Request.QueryString["lot"]))return Fail(403,"无此停车场权限");
                        if(post && module=="sync")return admin?SyncLegacy(db,store,user):Fail(403,"无操作权限");
                        if(!post && module=="stats")return Stats(store,user);
                        if(!post && module=="lot")return admin?LotDetail(store,user):Fail(403,"无操作权限");
                        if(module=="params")return admin?LotParams(store,tx,user,post):Fail(403,"无操作权限");
                        if(module=="payconfig")return admin?PayConfig(store,tx,user,post):Fail(403,"无操作权限");
                        Module spec;
                        if(!Modules.TryGetValue(module,out spec))return Fail(404,"页面不存在");
                        if((spec.Admin && !admin)||(post && !spec.Write))return Fail(403,"无操作权限");
                        if(!post)return Browse(store,spec,user,admin,module);
                        Save(store,spec,user,module);
                        tx.Commit();
                        return Json(new {saved=true});
                    }
                }
            }catch(ArgumentException e){return Fail(400,e is InputError?e.Message:"参数格式无效");}
            catch(DbException e){return Fail(409,MissingTable(e)?"运营库缺少数据表，请先执行 Database/SqlServer 中待执行的脚本":"数据库操作失败，请检查重复记录、关联配置和数据库连接");}
        }

        sealed class InputError:ArgumentException{public InputError(string error):base(error){}}
        static DateTime Day(string s){
            DateTime date;
            if(!DateTime.TryParseExact(s,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date)
                ||date.Year<1753||date>=DateTime.MaxValue.Date)throw new InputError("日期无效");
            return date;
        }
        ActionResult Browse(Store db,Module m,string user,bool admin,string module)
        {
            var q=Request.QueryString;
            var values=new List<object>();
            Func<object,string> add=v=>{values.Add(v);return "@v"+(values.Count-1);};
            string where=" WHERE 1=1";
            if(!m.Global){
                var scope="t.LotCode IN ("+Scope(add(user))+")";
                where+=" AND ("+scope+(module=="audit"?" OR t.LotCode IS NULL":"")+")";
                if(!string.IsNullOrEmpty(q["lot"]))where+=" AND t.LotCode="+add(q["lot"]);
            }
            if(!string.IsNullOrWhiteSpace(q["q"])){
                // Escape wildcards so user input is matched literally; works on both SQL Server and MySQL.
                var text=q["q"].Trim();
                if(text.Length>100)throw new InputError("关键词过长");
                var term=add("%"+Regex.Replace(text,@"[!%_\[]","!$0")+"%");
                where+=" AND ("+string.Join(" OR ",m.Columns.Where(c=>!Numeric.Contains(c)&&!c.EndsWith("At")&&c!="StatDay")
                    .Select(c=>"t."+c+" LIKE "+term+" ESCAPE '!'"))+")";
            }
            if(m.Time!=null){
                if(!string.IsNullOrEmpty(q["start"]))where+=" AND t."+m.Time+">="+add(Day(q["start"]));
                if(!string.IsNullOrEmpty(q["end"]))where+=" AND t."+m.Time+"<"+add(Day(q["end"]).AddDays(1));
                if(string.CompareOrdinal(q["start"],q["end"])>0 && !string.IsNullOrEmpty(q["end"]))throw new InputError("结束日期不能早于开始日期");
            }
            foreach(var c in Filters.Intersect(m.Columns))
                if(!string.IsNullOrEmpty(q[c]))where+=" AND t."+c+"="+add(q[c]);
            int page;
            if(!int.TryParse(q["page"]??"1",out page)||page<1||page>1000000)throw new InputError("页码无效");
            // 导出：按当前筛选条件一次取出（上限 5000 行），并记入操作日志。
            bool export=q["export"]=="1";
            int size=export?MaxExport:20;
            if(export)page=1;
            string source=" FROM "+m.Source+where;
            var amount=m.Columns.FirstOrDefault(c=>c=="Amount"||c=="Revenue"||c=="ReceivedAmount");
            var summary=db.Rows("SELECT COUNT(*) AS RowCountValue"+(amount==null?"":",SUM(t."+amount+") AS TotalAmount")+source,values.ToArray())[0];
            var order=(m.Time==null?"":"t."+m.Time+" DESC,")+string.Join(",",m.Keys.Select(k=>"t."+k));
            var sql="SELECT * FROM (SELECT "+string.Join(",",m.Columns.Select(c=>c=="DatabaseRef"?
                "CASE WHEN t.ConnectionCipher IS NULL THEN 0 ELSE 1 END AS DatabaseRef":"t."+c+" AS "+c))+
                ",ROW_NUMBER() OVER (ORDER BY "+order+") AS RowNum"+source+") r WHERE RowNum BETWEEN "+add(size*page-size+1)+" AND "+add(size*page)+" ORDER BY RowNum";
            var rows=db.Rows(sql,values.ToArray());
            if(export)db.Exec("INSERT INTO PP_Audit(EventId,AccountName,LotCode,ActionCode,TargetRef) VALUES (@v0,@v1,@v2,@v3,@v4)",
                Guid.NewGuid().ToString("N"),user,string.IsNullOrEmpty(q["lot"])?null:q["lot"],module+".export",rows.Count+" 行");
            if(module=="lots")foreach(var row in rows)row["DatabaseRef"]=Convert.ToInt32(row["DatabaseRef"])==0?"服务器变量":"已加密保存";
            // 旧记录车牌与历史流水页一致做遮挡；搜索仍按完整车牌匹配。
            if(m.Columns.Contains("Plate"))foreach(var row in rows)if(row["Plate"]!=null)row["Plate"]=Report.Mask((string)row["Plate"]);
            // 商户、开票企业附带参数完整度（不含参数内容）。
            if(module=="merchants"){
                var routes=db.Rows("SELECT LotCode,Wallet,MerchantKey FROM PP_PayRoute");
                var rates=db.Rows("SELECT LotCode,Scope,ParamValue FROM PP_LotParam WHERE ParamKey='FeeRate'");
                foreach(var row in rows){
                    row["ParamStatus"]=ParamStatus(db,(string)row["LotCode"],"merchant:"+row["MerchantKey"],"channel:"+row["ChannelCode"]);
                    row["FeeRate"]=rates.Where(r=>object.Equals(r["LotCode"],row["LotCode"])&&object.Equals(r["Scope"],"merchant:"+row["MerchantKey"])).Select(r=>r["ParamValue"]).FirstOrDefault();
                    row["Wallets"]=string.Join(",",routes.Where(r=>object.Equals(r["LotCode"],row["LotCode"])&&object.Equals(r["MerchantKey"],row["MerchantKey"])).Select(r=>(string)r["Wallet"]).OrderBy(w=>w=="wechat"?0:1));
                }
            }
            if(module=="issuers")foreach(var row in rows)row["ParamStatus"]=ParamStatus(db,(string)row["LotCode"],"invoice","invoice:"+row["ProviderCode"]);
            var result=Json(new {rows,summary,columns=m.Columns,keys=m.Keys,editable=m.Write,dated=m.Time!=null},JsonRequestBehavior.AllowGet);
            result.MaxJsonLength=int.MaxValue;
            return result;
        }
        const int MaxExport=5000;
        static readonly string[] Numeric={"SourceId","Discount","Enabled","DirectEnabled","AdsEnabled","CardEnabled","MonthlyEnabled","GraceMinutes","Amount","MonthCount","ReceivedAmount","Verified","Impressions","Clicks","Revenue","Scanned","Added","Updated","LastSourceId","FullScan","LegacyStatus","DiscountMinutes","Months"};
        static readonly string[] Filters={"Kind","Enabled","BizType","PayStatus","PostingStatus","RefundStatus","InvoiceStatus","Placement","Verified","Wallet","AccountRole","ChannelCode","Origin"};
    }
}

