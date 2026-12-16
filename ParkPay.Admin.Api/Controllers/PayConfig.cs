using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Web.Mvc;

namespace ParkPay.Management
{
    // 商户支付配置（仅平台运营）：选停车场（商户）→ 选支付渠道 → 按渠道填写商户号、终端号、渠道参数及适用的扫码方式，一次保存。
    // 一个停车场每个渠道一套配置，商户编码自动取渠道编码。商户、参数、支付路由在同一事务内写入。
    public sealed partial class AdminController
    {
        static readonly string[] AllWallets={"wechat","alipay"};

        ActionResult PayConfig(Store db,DbTransaction tx,string user,bool post)
        {
            var form=post?Request.Form:Request.QueryString;
            var lot=(form["LotCode"]??"").Trim();
            if(db.Scalar("SELECT LotCode FROM PP_Lot WHERE LotCode=@v0 AND LotCode IN ("+Scope("@v1")+")",lot,user)==null)
                return Fail(403,"请选择有权限的停车场");
            var key=(form["MerchantKey"]??"").Trim();
            string channel;
            Dictionary<string,object> merchant=null;
            if(key.Length>0){
                merchant=db.Rows("SELECT MerchantKey,ChannelCode,MerchantNo,TerminalNo,Enabled FROM PP_Merchant WHERE LotCode=@v0 AND MerchantKey=@v1",lot,key).SingleOrDefault();
                if(merchant==null)return Fail(404,"支付配置不存在，请刷新");
                channel=(string)merchant["ChannelCode"];
            }else{
                channel=(form["ChannelCode"]??"").Trim();
                if(db.Scalar("SELECT ChannelCode FROM PP_Channel WHERE ChannelCode=@v0",channel)==null)throw new InputError("请选择支付渠道");
            }
            ParamSchema schema;
            if(!ParamSchemas.TryGetValue("channel:"+channel,out schema))throw new InputError("该渠道尚无参数定义，需先开发对应支付接口");
            if(post){
                var saved=SavePayConfig(db,lot,channel,merchant,schema,user);
                tx.Commit();
                return Json(new {saved=true,MerchantKey=saved});
            }
            var routes=db.Rows(@"SELECT r.Wallet,r.MerchantKey,c.DisplayName FROM PP_PayRoute r
                JOIN PP_Merchant m ON m.LotCode=r.LotCode AND m.MerchantKey=r.MerchantKey
                JOIN PP_Channel c ON c.ChannelCode=m.ChannelCode WHERE r.LotCode=@v0",lot);
            var existing=merchant==null?db.Scalar("SELECT MerchantKey FROM PP_Merchant WHERE LotCode=@v0 AND ChannelCode=@v1",lot,channel) as string:null;
            List<object> fields;
            string keyError=null;
            byte[] master=null;
            try{ master=MasterKey(); if(master==null)keyError="服务器未配置 PARK_SECRET_KEY，暂不能保存密钥类参数"; }
            catch(InputError e){ keyError=e.Message; }
            if(merchant==null)fields=ParamFields(lot,"",schema,new List<Dictionary<string,object>>(),null);
            else{
                List<Dictionary<string,object>> rows;
                try{ rows=db.Rows("SELECT ParamKey,ParamValue,SecretCipher,UpdatedAt,UpdatedBy FROM PP_LotParam WHERE LotCode=@v0 AND Scope=@v1",lot,"merchant:"+key); }
                catch(DbException e){ if(MissingTable(e))return Fail(409,"运营库缺少参数表，请先执行 Database/SqlServer/006-lot-params.sql");throw; }
                fields=ParamFields(lot,"merchant:"+key,schema,rows,master,(string)merchant["MerchantNo"]);
            }
            Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            return Json(new {
                lot,channel,merchant,existing,keyError,
                schema=new {schema.Title,schema.Note,schema.Wallets,schema.MerchantNoLabel,schema.TerminalLabel,schema.TerminalRequired},
                fields,
                // 本场各扫码方式当前使用的配置，用于提示“保存后将替换”。
                routes=routes.Select(r=>new {Wallet=r["Wallet"],MerchantKey=r["MerchantKey"],Channel=r["DisplayName"]})
            },JsonRequestBehavior.AllowGet);
        }

        string SavePayConfig(Store db,string lot,string channel,Dictionary<string,object> merchant,ParamSchema schema,string user)
        {
            var form=Request.Form;
            var merchantNo=(form["MerchantNo"]??"").Trim();
            var terminal=(form["TerminalNo"]??"").Trim();
            if(merchantNo.Length==0)throw new InputError("请填写"+schema.MerchantNoLabel);
            if(schema.TerminalLabel==null)terminal="";
            else if(schema.TerminalRequired && terminal.Length==0)throw new InputError("请填写"+schema.TerminalLabel);
            if(merchantNo.Length>80||terminal.Length>64)throw new InputError("商户号或终端号过长");
            if(!System.Text.RegularExpressions.Regex.IsMatch(merchantNo+terminal,@"^[A-Za-z0-9_\-]*$"))throw new InputError("商户号、终端号只能包含字母、数字、下划线和短横线");
            var enabled=form["Enabled"]=="1"?1:0;
            var wallets=(form["Wallets"]??"").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();
            foreach(var w in wallets){
                if(!AllWallets.Contains(w))throw new InputError("扫码方式无效");
                if(!schema.Wallets.Contains(w))throw new InputError(schema.Title+"不支持"+(w=="alipay"?"支付宝":"微信")+"扫码");
            }
            if(enabled==0 && wallets.Length>0)throw new InputError("停用的配置不能用于扫码收款，请取消勾选扫码方式");
            string key;
            if(merchant==null){
                key=channel;
                if(db.Scalar("SELECT MerchantKey FROM PP_Merchant WHERE LotCode=@v0 AND (MerchantKey=@v1 OR ChannelCode=@v1)",lot,key)!=null)
                    throw new InputError("本场已有"+schema.Title+"支付配置，请在列表中编辑");
                db.Exec("INSERT INTO PP_Merchant(LotCode,MerchantKey,ChannelCode,MerchantNo,TerminalNo,Enabled) VALUES (@v0,@v1,@v2,@v3,@v4,@v5)",
                    lot,key,channel,merchantNo,terminal.Length==0?null:terminal,enabled);
            }else{
                key=(string)merchant["MerchantKey"];
                db.Exec("UPDATE PP_Merchant SET MerchantNo=@v2,TerminalNo=@v3,Enabled=@v4 WHERE LotCode=@v0 AND MerchantKey=@v1",
                    lot,key,merchantNo,terminal.Length==0?null:terminal,enabled);
            }
            db.Exec("INSERT INTO PP_Audit(EventId,AccountName,LotCode,ActionCode,TargetRef) VALUES (@v0,@v1,@v2,@v3,@v4)",
                Guid.NewGuid().ToString("N"),user,lot,"merchants."+(merchant==null?"create":"update"),lot+"/"+key);
            SaveParams(db,lot,"merchant:"+key,schema,user);
            // 扫码方式：勾选的改为使用本配置（替换原配置），取消勾选且原先指向本配置的撤销。
            var changes=new List<string>();
            foreach(var w in AllWallets){
                var current=db.Scalar("SELECT MerchantKey FROM PP_PayRoute WHERE LotCode=@v0 AND Wallet=@v1",lot,w) as string;
                if(wallets.Contains(w)){
                    if(current==key)continue;
                    if(current==null)db.Exec("INSERT INTO PP_PayRoute(LotCode,Wallet,MerchantKey) VALUES (@v0,@v1,@v2)",lot,w,key);
                    else db.Exec("UPDATE PP_PayRoute SET MerchantKey=@v2 WHERE LotCode=@v0 AND Wallet=@v1",lot,w,key);
                    changes.Add(w+"="+key);
                }else if(current==key){
                    db.Exec("DELETE FROM PP_PayRoute WHERE LotCode=@v0 AND Wallet=@v1",lot,w);
                    changes.Add(w+"-");
                }
            }
            if(changes.Count>0)
                db.Exec("INSERT INTO PP_Audit(EventId,AccountName,LotCode,ActionCode,TargetRef) VALUES (@v0,@v1,@v2,@v3,@v4)",
                    Guid.NewGuid().ToString("N"),user,lot,"routes.update",string.Join(",",changes));
            return key;
        }
    }
}
