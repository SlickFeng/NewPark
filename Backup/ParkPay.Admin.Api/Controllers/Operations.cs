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
            public Module(string table,string columns,string keys,bool write=false,bool admin=false,string time=null,bool joined=false)
            {
                Table="PP_"+table;
                Columns=columns.Split(' '); Keys=keys.Split(' ');
                Write=write; Admin=write||admin; Time=time;
                Global=!Columns.Contains("LotCode");
                Source=joined?"(SELECT r.*,p.LotCode FROM "+Table+" r JOIN PP_PayOrder p ON p.OrderNo=r.OrderNo) t":Table+" t";
            }
        }
        static readonly Dictionary<string,Module> Modules=new Dictionary<string,Module>{
            {"lots",new Module("Lot","LotCode DisplayName DatabaseType DatabaseRef DirectEnabled AdsEnabled CardEnabled MonthlyEnabled Enabled City ServicePhone GraceMinutes AddressText","LotCode",true)},
            {"domains",new Module("LotDomain","LotCode HostName Enabled","LotCode HostName",true)},
            {"accounts",new Module("Account","AccountName DisplayName LotCode AccountRole Enabled","AccountName",true)},
            {"grants",new Module("Account","LotCode AccountName DisplayName Enabled","AccountName",admin:true)},
            {"channels",new Module("Channel","ChannelCode DisplayName","ChannelCode",true)},
            {"merchants",new Module("Merchant","LotCode MerchantKey ChannelCode MerchantNo TerminalNo CredentialRef Enabled","LotCode MerchantKey",true)},
            {"routes",new Module("PayRoute","LotCode Wallet MerchantKey","LotCode Wallet",true)},
            {"orders",new Module("PayOrder","OrderNo LotCode BizType Amount PayStatus PostingStatus Wallet CreatedAt MerchantKey MonthCount PaidAt PostedAt SourceRef","OrderNo",time:"CreatedAt")},
            {"payments",new Module("Payment","OrderNo LotCode ReceivedAmount GatewayTxn MerchantKey ConfirmedAt","OrderNo",time:"ConfirmedAt")},
            {"callbacks",new Module("Callback","OrderNo LotCode Verified ResultCode ReceivedAt EventId","EventId",admin:true,time:"ReceivedAt",joined:true)},
            {"refunds",new Module("Refund","RefundNo OrderNo LotCode Amount RefundStatus CreatedAt","RefundNo",time:"CreatedAt",joined:true)},
            {"issuers",new Module("InvoiceProfile","LotCode SellerName TaxNo ProviderCode CredentialRef Enabled","LotCode",true)},
            {"invoices",new Module("Invoice","OrderNo LotCode InvoiceNo Amount InvoiceStatus CreatedAt IssuedAt RequestNo","OrderNo",time:"CreatedAt",joined:true)},
            {"slots",new Module("AdSlot","LotCode Placement NetworkCode UnitCode Enabled","LotCode Placement",true)},
            {"income",new Module("AdDaily","LotCode Placement StatDay Impressions Clicks Revenue","LotCode Placement StatDay",true,time:"StatDay")},
            {"audit",new Module("Audit","CreatedAt AccountName ActionCode LotCode TargetRef EventId","EventId",admin:true,time:"CreatedAt")}
        };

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
                    using(var tx=post&&module!="connection"?db.BeginTransaction(IsolationLevel.Serializable):null){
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
                                channels=admin?store.Rows("SELECT ChannelCode,DisplayName FROM PP_Channel ORDER BY ChannelCode"):null,
                                merchants=admin?store.Rows("SELECT t.LotCode,t.MerchantKey,t.Enabled FROM PP_Merchant t JOIN PP_LotGrant g ON g.LotCode=t.LotCode WHERE g.AccountName=@v0",user):null
                            },JsonRequestBehavior.AllowGet);
                        }
                        Module spec;
                        if(!Modules.TryGetValue(module,out spec))return Fail(404,"页面不存在");
                        if((spec.Admin && !admin)||(post && !spec.Write))return Fail(403,"无操作权限");
                        if(!admin && !string.IsNullOrEmpty(Request.QueryString["lot"]) && !object.Equals(store.Scalar("SELECT LotCode FROM PP_Account WHERE AccountName=@v0",user),Request.QueryString["lot"]))return Fail(403,"无此停车场权限");
                        if(!post)return Browse(store,spec,user,admin,module);
                        Save(store,spec,user,module);
                        tx.Commit();
                        return Json(new {saved=true});
                    }
                }
            }catch(ArgumentException e){return Fail(400,e is InputError?e.Message:"参数格式无效");}
            catch(DbException){return Fail(409,"数据库操作失败，请检查重复记录、关联配置和数据库连接");}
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
            string source=" FROM "+m.Source+where;
            var amount=m.Columns.FirstOrDefault(c=>c=="Amount"||c=="Revenue"||c=="ReceivedAmount");
            var summary=db.Rows("SELECT COUNT(*) AS RowCountValue"+(amount==null?"":",SUM(t."+amount+") AS TotalAmount")+source,values.ToArray())[0];
            var order=(m.Time==null?"":"t."+m.Time+" DESC,")+string.Join(",",m.Keys.Select(k=>"t."+k));
            var sql="SELECT * FROM (SELECT "+string.Join(",",m.Columns.Select(c=>c=="DatabaseRef"?
                "CASE WHEN t.ConnectionCipher IS NULL THEN 0 ELSE 1 END AS DatabaseRef":"t."+c+" AS "+c))+
                ",ROW_NUMBER() OVER (ORDER BY "+order+") AS RowNum"+source+") r WHERE RowNum BETWEEN "+add(20*page-19)+" AND "+add(20*page)+" ORDER BY RowNum";
            var rows=db.Rows(sql,values.ToArray());
            if(module=="lots")foreach(var row in rows)row["DatabaseRef"]=Convert.ToInt32(row["DatabaseRef"])==0?"服务器变量":"已加密保存";
            return Json(new {rows,summary,columns=m.Columns,keys=m.Keys,editable=m.Write,dated=m.Time!=null},JsonRequestBehavior.AllowGet);
        }
        static readonly string[] Numeric={"Enabled","DirectEnabled","AdsEnabled","CardEnabled","MonthlyEnabled","GraceMinutes","Amount","MonthCount","ReceivedAmount","Verified","Impressions","Clicks","Revenue"};
        static readonly string[] Filters={"Enabled","BizType","PayStatus","PostingStatus","RefundStatus","InvoiceStatus","Placement","Verified","Wallet","AccountRole","ChannelCode"};
    }
}

