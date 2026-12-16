using System;
using System.Data.Common;
using System.Web.Mvc;

namespace ParkPay
{
    public sealed class PayController : Controller
    {
        static readonly Lazy<LotDirectory> Directory=new Lazy<LotDirectory>(()=>{
            var connection=ParkConnections.Get("PARK_MANAGE_DB");
            return string.IsNullOrWhiteSpace(connection)?null:
                new LotDirectory(new ManagementLotSource(connection),null,TimeSpan.FromMinutes(1),TimeSpan.FromSeconds(15));
        });

        [HttpGet]
        public ActionResult Index()
        {
#if DEBUG
            if(Request.IsLocal && Request.Url.Host=="localhost")
            {
                // Local preview: ?host= simulates scanning that domain. Without it, show the static sample.
                var host=Request.QueryString["host"];
                if(string.IsNullOrEmpty(host))return View("~/Views/Preview.cshtml");
                LotSite site;
                try{ site=Directory.Value==null?null:Directory.Value.Resolve(host); }
                catch(DbException){ Response.StatusCode=503; return Content("无法读取运营库"); }
                if(site==null)return HttpNotFound();
                return View("~/Views/Preview.cshtml",site);
            }
#endif
            // Live payment flow is not yet complete: production still returns 404, and unregistered domains will never fall back to another lot.
            return HttpNotFound();
        }
    }
}
