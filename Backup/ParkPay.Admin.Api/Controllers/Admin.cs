using System;
using System.Configuration;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace ParkPay.Management
{
    public class Application : HttpApplication
    {
        protected void Application_Start()
        {
            RouteTable.Routes.MapRoute("access","auth/{command}",new {controller="Admin",action="Access"});
            RouteTable.Routes.MapRoute("reports","reports/{key}",new {controller="Admin",action="Index",key="pay"});
            RouteTable.Routes.MapRoute("operations","ops/{module}",new {controller="Admin",action="Operations"});
        }
    }
    public class Dashboard
    {
        public Dictionary<string,string> Lots = new Dictionary<string,string>();
        public Dictionary<string,string> Connections = new Dictionary<string,string>();
        public Dictionary<string,string> Providers = new Dictionary<string,string>();
        public string Lot, Key, Start, End;
        public int Page;
        public Report[] Reports;
        public Report Selected { get { return Reports.Single(r=>r.Key==Key); } }

    }
    public sealed partial class AdminController : Controller
    {
        static DbConnection Connect(string connection)
        {
            // 运营库 parkmanage 固定为 SQL Server（云端 2008 R2）。
            return new System.Data.SqlClient.SqlConnection(connection);
        }
        static void LoadLots(Dashboard m,string user)
        {
            if(string.IsNullOrWhiteSpace(user)) return;
            var management=ParkConnections.Get("PARK_MANAGE_DB");
            if(string.IsNullOrEmpty(management)) return;
            using(var db=Connect(management))
            using(var cmd=db.CreateCommand())
            {
                cmd.CommandText="SELECT l.LotCode,l.DisplayName,l.DatabaseRef,l.ConnectionCipher,l.DatabaseType FROM PP_Lot l WHERE l.Enabled=1 AND l.LotCode IN ("+Scope("@v0")+") ORDER BY l.LotCode";
                var account=cmd.CreateParameter();
                account.ParameterName="@v0"; account.Value=user; cmd.Parameters.Add(account);
                db.Open();
                using(var rows=cmd.ExecuteReader())
                while(rows.Read())
                    if(System.Text.RegularExpressions.Regex.IsMatch(rows.GetString(0),@"\A[a-zA-Z0-9_]{1,32}\z")
                        && rows.GetString(2)=="PARK_DB_"+rows.GetString(0))
                    {
                        m.Lots.Add(rows.GetString(0),rows.GetString(1));
                        m.Providers.Add(rows.GetString(0),rows.GetString(4));
                        m.Connections.Add(rows.GetString(0),rows.IsDBNull(3)?null:rows.GetString(3));
                    }
            }
        }
        string Actor(){return ValidHost()?SessionActor():null;}
        bool ValidHost()
        {
            Response.Cache.SetNoStore();
            var cfg=ConfigurationManager.AppSettings;
            Response.TrySkipIisCustomErrors=true;
            if(!string.Equals(Request.Url.Host,cfg["AdminHost"],StringComparison.OrdinalIgnoreCase)) return false;
#if DEBUG
            // 本机调试版只接受本机 localhost 的 HTTP 请求；发布版必须 HTTPS。
            return Request.IsLocal && Request.Url.Host=="localhost";
#else
            return Request.IsSecureConnection;
#endif
        }
        [HttpGet]
        public ActionResult Index(string key,string lot,DateTime? start,DateTime? end,int page=1)
        {
            var user=Actor();
            if(string.IsNullOrEmpty(user)) return new HttpStatusCodeResult(403);
            var m=new Dashboard();
            LoadLots(m,user);
            lot=lot??m.Lots.Keys.FirstOrDefault();
            if(lot==null || !m.Lots.ContainsKey(lot)) return new HttpStatusCodeResult(403);
            if(!ModelState.IsValid || start>end || start<new DateTime(1753,1,1) || end<new DateTime(1753,1,1)
                || end>=DateTime.MaxValue.Date || page<1 || page>1000000 || !Report.All.Any(r=>r.Key==key))
                return new HttpStatusCodeResult(400);
            m.Start=string.Format("{0:yyyy-MM-dd}",start);
            m.End=string.Format("{0:yyyy-MM-dd}",end);
            m.Page=page; m.Key=key; m.Lot=lot;
            try{ using(var db=LotConnection(m.Providers[lot],SavedConnection(lot,m.Connections[lot])))
                        {
                db.Open();
                m.Reports=Report.All.Select(x=>Report.Read(db,x.Key,start.HasValue?start.Value.Date:start,
                    end.HasValue?end.Value.Date.AddDays(1):end,page,x.Key!=key)).ToArray();
            }
            }catch(DbException){return Fail(503,"无法读取车场数据，请检查连接和业务表");}catch(InputError e){return Fail(503,e.Message);}
            return Json(new {
                m.Lots, m.Lot, m.Key, m.Page, m.Start, m.End,
                Summaries=m.Reports.Select(r=>new {r.Key,r.Title,r.Total,r.Count,r.Label}),
                Rows=m.Selected.Rows
            },JsonRequestBehavior.AllowGet);
        }
    }
}




