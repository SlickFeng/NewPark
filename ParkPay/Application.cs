using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace ParkPay
{
    public class Application : HttpApplication
    {
        protected void Application_Start()
        {
            RouteTable.Routes.MapRoute("parking", "{controller}/{action}/{id}",
                new { controller="Pay", action="Index", id=UrlParameter.Optional },
                new { controller="Pay|Order|ZhiFu|FaPiao|Home" });
        }
    }
}
