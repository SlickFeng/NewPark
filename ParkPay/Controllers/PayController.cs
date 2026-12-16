﻿using System;
using System.Data.Common;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.Web.Mvc;

namespace ParkPay
{
    public sealed class PayController : Controller
    {
        static readonly Lazy<LotDirectory> Directory=new Lazy<LotDirectory>(()=>{
            var connection=Manage;
            return string.IsNullOrWhiteSpace(connection)?null:
                new LotDirectory(new ManagementLotSource(connection),null,TimeSpan.FromMinutes(1),TimeSpan.FromSeconds(15));
        });
        static string Manage{get{return ParkConnections.Get("PARK_MANAGE_DB");}}

        // 在线缴费目前只在本机调试版开放（模拟支付）；真实渠道接入并验证前，生产环境一律 404。
        bool Preview{get{
#if DEBUG
            return Request.IsLocal&&Request.Url.Host=="localhost";
#else
            return false;
#endif
        }}

        // 本机预览用 host 参数模拟扫码的域名；生产按请求域名识别。未登记的域名不回退到其他车场。
        LotSite Site()
        {
            var host=Preview?Request["host"]:Request.Url.Host;
            return Directory.Value==null?null:Directory.Value.Resolve(host);
        }

        [HttpGet]
        public ActionResult Index()
        {
            if(!Preview)return HttpNotFound();
            if(string.IsNullOrEmpty(Request.QueryString["host"]))return View("~/Views/Preview.cshtml");
            LotSite site;
            try{ site=Site(); }
            catch(DbException){ Response.StatusCode=503; return Content("无法读取运营库"); }
            if(site==null)return HttpNotFound();
            ViewBag.Wallets=WalletStatus(site.LotCode);
            ViewBag.Available=string.Join(",",PaySettings.Wallets(Manage,site.LotCode));
            return View("~/Views/Preview.cshtml",site);
        }

        // 查询停车费或月卡续费金额（只读车场库）。
        [HttpPost]
        public ActionResult Query(string plate,string card)
        {
            return Api(site=>{
                var p=Parking.NormalizePlate(plate); var c=p==null?Parking.NormalizeCard(card):null;
                if(p==null&&c==null)return Fail(400,plate!=null?"请输入完整的车牌号码":"请输入正确的卡号");
                if(c!=null&&!site.CardEnabled&&!site.MonthlyEnabled)return Fail(400,"本场未开通卡号缴费");
                using(var lot=LotDatabase.Open(Manage,site.LotCode))
                    return Json(new{quote=Parking.View(Parking.Quote(lot,site,Engine(site.LotCode),p,c,DateTime.Now))});
            });
        }

        // 下单：服务器重新计算金额，与页面确认的金额不一致时返回新金额，不下单。
        [HttpPost]
        public ActionResult Order(string plate,string card,int months=0,decimal expected=0)
        {
            return Api(site=>{
                var p=Parking.NormalizePlate(plate); var c=p==null?Parking.NormalizeCard(card):null;
                if(p==null&&c==null)return Fail(400,"请重新查询后再支付");
                var wallet=Wallet();
                if(wallet==null)return Fail(400,"请选择微信支付或支付宝支付");
                decimal amount;
                var orderNo=Orders.Create(Manage,site,Engine(site.LotCode),wallet,p,c,months,expected,out amount);
                return Json(new{orderNo,amount,wallet,simulate=Preview});
            });
        }

        // 本机预览：模拟渠道支付成功的回调（不连接任何支付渠道，不产生扣款）。
        [HttpPost]
        public ActionResult Simulate(string orderNo)
        {
            if(!Preview)return HttpNotFound();
            return Api(site=>{
                var amount=Orders.Amount(Manage,site.LotCode,orderNo??"");
                if(amount==null)return Fail(404,"订单不存在");
                Orders.Confirm(Manage,site.LotCode,orderNo,"SIM"+orderNo,amount.Value,"SIMULATED");
                return Json(new{order=Orders.Status(Manage,site.LotCode,orderNo)});
            });
        }

        // 订单结果：支付成功后页面轮询，直到车场入账完成或失败。
        [HttpGet]
        public ActionResult Status(string orderNo)
        {
            return Api(site=>{
                var order=Orders.Status(Manage,site.LotCode,orderNo??"");
                return order==null?Fail(404,"订单不存在"):Json(new{order},JsonRequestBehavior.AllowGet);
            });
        }

        ActionResult Api(Func<LotSite,ActionResult> run)
        {
            Response.Cache.SetNoStore();
            if(!Preview)return HttpNotFound();
            if(Request.HttpMethod=="POST"&&Request.Headers["X-ParkPay"]!="pay")return Fail(400,"请求无效");
            try{
                var site=Site();
                if(site==null)return Fail(404,"未识别的停车场");
                return run(site);
            }
            catch(OrderException e){ Response.StatusCode=409; return Json(new{message=e.Message,quote=e.Quote},JsonRequestBehavior.AllowGet); }
            catch(LotDataException e){ return Fail(503,e.Message+"，请稍后再试或到岗亭缴费"); }
            catch(PaySettingsException e){ Trace.TraceError(e.Message); return Fail(503,"本场收款配置有误，请到岗亭缴费"); }
            catch(SqlException e){ Trace.TraceError(e.ToString()); return Fail(503,"车场系统繁忙，请稍后再试"); }
        }

        ActionResult Fail(int status,string message)
        {
            Response.StatusCode=status;
            Response.TrySkipIisCustomErrors=true;
            return Json(new{message},JsonRequestBehavior.AllowGet);
        }

        // 支付方式按扫码环境确定：微信内只能微信支付，支付宝内只能支付宝支付，不采用页面传来的选择；
        // 普通浏览器由用户在页面上选择微信或支付宝。
        string Wallet()
        {
            var ua=Request.UserAgent??"";
            if(ua.IndexOf("MicroMessenger",StringComparison.OrdinalIgnoreCase)>=0)return "wechat";
            if(ua.IndexOf("AlipayClient",StringComparison.OrdinalIgnoreCase)>=0)return "alipay";
            var scan=Request["scan"];
            if(Preview&&(scan=="wechat"||scan=="alipay"))return scan;   // 本机预览模拟扫码环境
            var w=Request["wallet"];
            return w=="wechat"||w=="alipay"?w:null;
        }

        // 计费版本：运营库参数（范围 billing，参数 FeeEngine），未设置时按东雅轩版本。
        static string Engine(string lot)
        {
            using(var db=new SqlConnection(Manage)){
                db.Open();
                var v=LotDatabase.Scalar(db,null,"SELECT ParamValue FROM PP_LotParam WHERE LotCode=@v0 AND Scope='billing' AND ParamKey='FeeEngine'",lot) as string;
                return v=="hui"||v=="xie"?v:"dong";
            }
        }

#if DEBUG
        // 本机预览：核对运营端配置的支付路由、商户和参数能否被缴费端读取并解密。只显示渠道和参数个数，不显示参数内容。
        static string WalletStatus(string lot)
        {
            var parts=new System.Collections.Generic.List<string>();
            foreach(var wallet in new[]{"wechat","alipay"}){
                var name=wallet=="wechat"?"微信":"支付宝";
                try{
                    var s=PaySettings.Load(Manage,lot,wallet);
                    parts.Add(s==null?name+"未配置收款商户":name+"→"+s.ChannelCode+" 商户 "+s.MerchantKey+"，参数 "+(s.Values.Count+s.Secrets.Count)+" 项");
                }catch(PaySettingsException e){ parts.Add(name+"："+e.Message); }
                catch(DbException){ parts.Add(name+"：无法读取商户参数（请确认已执行 006）"); }
            }
            return string.Join("；",parts);
        }
#endif
    }
}
