using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using ParkPay.Common;

namespace ParkPay.Management
{
    // 收款商户与开票参数（PP_LotParam，脚本 006）。仅平台运营可读写。
    // 普通参数明文保存；密钥、证书用 SecretBox 加密保存。平台运营查看、编辑时解密显示原文以便核对（证书只显示摘要），负责人无权访问。
    public sealed partial class AdminController
    {
        sealed class ParamSpec
        {
            public string Key,Label,Hint;
            public bool Secret,Required,File,Https,Rate;
            public int Max;
        }
        sealed class ParamSchema
        {
            // 商户号、终端号在该渠道的叫法；TerminalLabel 为 null 表示该渠道不用终端号。
            public string Title,Note,MerchantNoLabel="商户号",TerminalLabel;
            public bool TerminalRequired;
            public string[] Wallets;
            public ParamSpec[] Fields;
        }
        static ParamSpec P(string key,string label,bool required=true,bool secret=false,string hint=null,int max=128,bool file=false,bool https=false,bool rate=false)
        {
            return new ParamSpec{Key=key,Label=label,Required=required,Secret=secret||file,Hint=hint,Max=max,File=file,Https=https,Rate=rate};
        }
        // 支付费率：各渠道通用，只记录，不参与任何计算。
        static ParamSpec FeeRate(){ return P("FeeRate","支付费率（%）",hint:"只记录，不参与任何计算。例如 0.38 表示 0.38%",max:10,rate:true); }
        static readonly string[] BothWallets={"wechat","alipay"};
        // 键为 channel:渠道编码 或 invoice:开票服务商。参数名称对照旧部署配置项，取值按各场开户资料填写。
        static readonly Dictionary<string,ParamSchema> ParamSchemas=new Dictionary<string,ParamSchema>{
            {"channel:wechat",new ParamSchema{Title="微信官方支付",Wallets=new[]{"wechat"},
                MerchantNoLabel="微信支付商户号（旧配置 WebChatMchId）",
                Note="资金直接进入该微信支付商户。只能用于微信扫码。",
                Fields=new[]{
                    FeeRate(),
                    P("AppId","公众号 AppID",hint:"旧配置 AppId，wx 开头",max:32),
                    P("AppSecret","公众号 AppSecret",secret:true,hint:"旧配置 AppSecret，用于获取付款人 openid"),
                    P("ApiKey","商户 API 密钥",secret:true,hint:"旧配置 AppKey，商户平台 → API 安全中设置的 32 位密钥"),
                    P("ApiCert","商户 API 证书（apiclient_cert.p12）",required:false,file:true,hint:"退款时使用，证书密码为商户号")}}},
            {"channel:zhifu",new ParamSchema{Title="上海富友",Wallets=BothWallets,
                MerchantNoLabel="富友商户号（旧配置 mchntid）",TerminalLabel="富友终端号（旧配置 terminalid）",TerminalRequired=true,
                Note="资金直接进入该富友商户，微信、支付宝扫码均可使用。",
                Fields=new[]{
                    FeeRate(),
                    P("SignKey","签名密钥",secret:true,hint:"旧配置 miyao")}}},
            {"channel:abc",new ParamSchema{Title="农业银行",Wallets=BothWallets,
                MerchantNoLabel="商户号（旧配置 mchntid）",TerminalLabel="终端号（旧配置 terminalid）",TerminalRequired=true,
                Note="资金直接进入该农行商户，微信、支付宝扫码均可使用。",
                Fields=new[]{
                    FeeRate(),
                    P("SignKey","签名密钥",secret:true,hint:"旧配置 miyao"),
                    P("Sign","签名参数",secret:true,hint:"旧配置 sign"),
                    P("SignKeyName","签名密钥标识",secret:true,hint:"旧配置 signkey"),
                    P("BillName","账单名称",hint:"旧配置 billName",max:64),
                    P("EpayCode","缴费项目编号",hint:"旧配置 epayCode",max:64),
                    P("BankMerchantId","农行商户号",hint:"旧配置 merchantId",max:64),
                    P("ReceiveMerchantId","收款商户号",hint:"旧配置 rcvMerchantId",max:64)}}},
            {"channel:nongshang",new ParamSchema{Title="农商行",Wallets=BothWallets,
                MerchantNoLabel="商户号（旧配置 MchId）",
                Note="资金直接进入该农商行商户，微信、支付宝扫码均可使用。",
                Fields=new[]{
                    FeeRate(),
                    P("GatewayUrl","接口地址",hint:"旧配置 Url",max:200),
                    P("AppId","AppID",hint:"旧配置 AppId",max:64),
                    P("AppSecret","AppSecret",secret:true,hint:"旧配置 AppSecret"),
                    P("MchKey","商户密钥",secret:true,hint:"旧配置 MchKey"),
                    P("AcceptorId","受理方标识",hint:"旧配置 card_accptr_id",max:64),
                    P("AcceptorTerminalId","受理终端号",hint:"旧配置 card_accptr_termnl_id",max:64)}}},
            {"invoice:nuonuo",new ParamSchema{Title="诺诺电子发票",
                Note="销方税号使用开票企业中填写的纳税人识别号（旧配置 taxnum）。",
                Fields=new[]{
                    P("ApiUrl","接口地址",hint:"诺诺开放平台正式环境地址，须以 https:// 开头",max:200,https:true),
                    P("AppKey","appKey",hint:"旧配置 pappKey",max:64),
                    P("AppSecret","appSecret",secret:true,hint:"旧配置 pappSecret")}}}
        };
        const int MaxCertBytes=64*1024;

        static byte[] MasterKey()
        {
            try{ return SecretBox.ParseKey(ParkConnections.Get(SecretBox.KeyName)); }
            catch(CryptographicException e){ throw new InputError(e.Message); }
        }

        // 范围：merchant:商户编码 或 invoice。返回该范围对应的参数定义及渠道名称；范围不存在时抛 InputError。
        static ParamSchema SchemaFor(Store db,string lot,string scope,out string owner)
        {
            ParamSchema schema;
            if(scope!=null && scope.StartsWith("merchant:",StringComparison.Ordinal)){
                var channel=db.Scalar("SELECT ChannelCode FROM PP_Merchant WHERE LotCode=@v0 AND MerchantKey=@v1",lot,scope.Substring(9)) as string;
                if(channel==null)throw new InputError("商户不存在");
                owner=channel;
                if(!ParamSchemas.TryGetValue("channel:"+channel,out schema))throw new InputError("渠道 "+channel+" 尚无参数定义，需先开发对应支付接口");
                return schema;
            }
            if(scope=="invoice"){
                var provider=db.Scalar("SELECT ProviderCode FROM PP_InvoiceProfile WHERE LotCode=@v0",lot) as string;
                if(provider==null)throw new InputError("请先新增本场开票企业");
                owner=provider;
                if(!ParamSchemas.TryGetValue("invoice:"+provider,out schema))throw new InputError("开票服务商 "+provider+" 尚无参数定义");
                return schema;
            }
            throw new InputError("参数范围无效");
        }

        // 某范围参数的完整度：missing 为缺少的必填项名称。表尚未创建时返回 null。
        static List<string> MissingParams(Store db,string lot,string scope,ParamSchema schema)
        {
            HashSet<string> saved;
            try{
                saved=new HashSet<string>(db.Rows("SELECT ParamKey FROM PP_LotParam WHERE LotCode=@v0 AND Scope=@v1 AND (ParamValue IS NOT NULL OR SecretCipher IS NOT NULL)",lot,scope)
                    .Select(r=>(string)r["ParamKey"]));
            }catch(DbException e){ if(MissingTable(e))return null; throw; }
            return schema.Fields.Where(f=>f.Required && !saved.Contains(f.Key)).Select(f=>f.Label).ToList();
        }
        static string ParamStatus(Store db,string lot,string scope,string schemaKey)
        {
            ParamSchema schema;
            if(!ParamSchemas.TryGetValue(schemaKey,out schema))return "无参数定义";
            var missing=MissingParams(db,lot,scope,schema);
            return missing==null?"待执行 006":missing.Count==0?"完整":"缺 "+missing.Count+" 项";
        }

        ActionResult LotParams(Store db,DbTransaction tx,string user,bool post)
        {
            var form=post?Request.Form:Request.QueryString;
            var lot=(form["LotCode"]??"").Trim();
            var scope=(form["Scope"]??"").Trim();
            if(db.Scalar("SELECT LotCode FROM PP_Lot WHERE LotCode=@v0 AND LotCode IN ("+Scope("@v1")+")",lot,user)==null)
                return Fail(403,"无此停车场权限");
            string owner;
            var schema=SchemaFor(db,lot,scope,out owner);
            if(post){
                var note=SaveParams(db,lot,scope,schema,user);
                tx.Commit();
                return Json(new {saved=true,note});
            }
            List<Dictionary<string,object>> rows;
            try{ rows=db.Rows("SELECT ParamKey,ParamValue,SecretCipher,UpdatedAt,UpdatedBy FROM PP_LotParam WHERE LotCode=@v0 AND Scope=@v1",lot,scope); }
            catch(DbException e){ if(MissingTable(e))return Fail(409,"运营库缺少参数表，请先执行 Database/SqlServer/006-lot-params.sql");throw; }
            byte[] key=null;string keyError=null;
            try{ key=MasterKey(); if(key==null)keyError="服务器未配置 PARK_SECRET_KEY，暂不能保存密钥类参数"; }
            catch(InputError e){ keyError=e.Message; }
            var fields=ParamFields(lot,scope,schema,rows,key);
            Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            return Json(new {lot,scope,owner,schema.Title,schema.Note,schema.Wallets,fields,keyError},JsonRequestBehavior.AllowGet);
        }


        static List<object> ParamFields(string lot,string scope,ParamSchema schema,List<Dictionary<string,object>> rows,byte[] key,string certPassword=null)
        {
            return schema.Fields.Select(f=>{
                    var row=rows.FirstOrDefault(r=>(string)r["ParamKey"]==f.Key);
                    var cipher=row==null?null:row["SecretCipher"] as string;
                    bool? readable=null;
                    string plain=null,certInfo=null;
                    if(f.Secret && cipher!=null && key!=null){
                        try{
                            var bytes=SecretBox.Open(key,SecretBox.Context(lot,scope,f.Key),cipher); readable=true;
                            if(f.File)certInfo=DescribeCertificate(bytes,certPassword);
                            else plain=Encoding.UTF8.GetString(bytes);
                        }
                        catch(CryptographicException){ readable=false; }
                    }
                    return new {
                        f.Key,f.Label,f.Hint,f.Secret,f.Required,f.File,f.Max,f.Rate,
                        Value=f.Secret?plain:row==null?null:row["ParamValue"],CertInfo=certInfo,
                        Saved=row!=null&&(row["ParamValue"]!=null||cipher!=null),
                        Readable=readable,
                        UpdatedAt=row==null?null:row["UpdatedAt"],UpdatedBy=row==null?null:row["UpdatedBy"]
                    };
                }).Cast<object>().ToList();
        }

        // 普通参数：填写即保存，清空即删除。密钥参数：填写则替换，留空保留原值，勾选 clear 才删除。
        string SaveParams(Store db,string lot,string scope,ParamSchema schema,string user)
        {
            var form=Request.Unvalidated.Form;
            var clear=new HashSet<string>((form["clear"]??"").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries));
            var changed=new List<string>();
            string note=null;
            byte[] key=null;
            foreach(var f in schema.Fields){
                var raw=(form[f.Key]??"").Trim();
                if(f.Secret){
                    // 证书：不选文件表示保留，勾选 clear 才删除。其他密钥：按显示的原文保存，清空即删除，未改动不重写。
                    if(raw.Length==0){
                        if((!f.File||clear.Contains(f.Key)) && db.Exec("DELETE FROM PP_LotParam WHERE LotCode=@v0 AND Scope=@v1 AND ParamKey=@v2",lot,scope,f.Key)>0)changed.Add(f.Key+"-");
                        continue;
                    }
                    byte[] plain;
                    if(f.File){
                        try{ plain=Convert.FromBase64String(raw); }catch(FormatException){ throw new InputError(f.Label+"读取失败，请重新选择文件"); }
                        if(plain.Length==0||plain.Length>MaxCertBytes)throw new InputError(f.Label+"文件大小应在 64 KB 以内");
                        note=CheckCertificate(db,lot,scope,f,plain)??note;
                    }else{
                        if(raw.Length>f.Max)throw new InputError(f.Label+"过长");
                        if(Regex.IsMatch(raw,@"[\x00-\x1f]"))throw new InputError(f.Label+"包含无效字符");
                        plain=Encoding.UTF8.GetBytes(raw);
                    }
                    if(key==null){ key=MasterKey(); if(key==null)throw new InputError("服务器未配置 PARK_SECRET_KEY，不能保存"+f.Label); }
                    if(!f.File){
                        var saved=db.Scalar("SELECT SecretCipher FROM PP_LotParam WHERE LotCode=@v0 AND Scope=@v1 AND ParamKey=@v2",lot,scope,f.Key) as string;
                        if(saved!=null){
                            try{ if(Encoding.UTF8.GetString(SecretBox.Open(key,SecretBox.Context(lot,scope,f.Key),saved))==raw)continue; }
                            catch(CryptographicException){}
                        }
                    }
                    Upsert(db,lot,scope,f.Key,null,SecretBox.Seal(key,SecretBox.Context(lot,scope,f.Key),plain),user);
                    changed.Add(f.Key);
                    continue;
                }
                if(raw.Length==0){
                    if(db.Exec("DELETE FROM PP_LotParam WHERE LotCode=@v0 AND Scope=@v1 AND ParamKey=@v2",lot,scope,f.Key)>0)changed.Add(f.Key+"-");
                    continue;
                }
                if(raw.Length>f.Max)throw new InputError(f.Label+"过长");
                if(Regex.IsMatch(raw,@"[\x00-\x1f<>]"))throw new InputError(f.Label+"包含无效字符");
                if(f.Rate){
                    decimal rate;
                    if(!decimal.TryParse(raw,System.Globalization.NumberStyles.AllowDecimalPoint,System.Globalization.CultureInfo.InvariantCulture,out rate)||rate<0||rate>100||decimal.Round(rate,4)!=rate)
                        throw new InputError(f.Label+"请填写 0 到 100 之间的数字，最多四位小数");
                    raw=rate.ToString("0.####",System.Globalization.CultureInfo.InvariantCulture);
                }
                if(f.Https){
                    Uri uri;
                    if(!Uri.TryCreate(raw,UriKind.Absolute,out uri)||uri.Scheme!=Uri.UriSchemeHttps||!string.IsNullOrEmpty(uri.UserInfo))
                        throw new InputError(f.Label+"须为完整的 https:// 地址");
                }
                var old=db.Scalar("SELECT ParamValue FROM PP_LotParam WHERE LotCode=@v0 AND Scope=@v1 AND ParamKey=@v2",lot,scope,f.Key) as string;
                if(old==raw)continue;
                Upsert(db,lot,scope,f.Key,raw,null,user);
                changed.Add(f.Key);
            }
            if(changed.Count>0){
                var target=(scope+" "+string.Join(",",changed));
                db.Exec("INSERT INTO PP_Audit(EventId,AccountName,LotCode,ActionCode,TargetRef) VALUES (@v0,@v1,@v2,@v3,@v4)",
                    Guid.NewGuid().ToString("N"),user,lot,"params.update",target.Substring(0,Math.Min(100,target.Length)));
            }
            return changed.Count==0?"没有改动":note;
        }

        static void Upsert(Store db,string lot,string scope,string key,string value,string cipher,string user)
        {
            if(db.Exec("UPDATE PP_LotParam SET ParamValue=@v3,SecretCipher=@v4,UpdatedAt=GETDATE(),UpdatedBy=@v5 WHERE LotCode=@v0 AND Scope=@v1 AND ParamKey=@v2",lot,scope,key,value,cipher,user)==0)
                db.Exec("INSERT INTO PP_LotParam(LotCode,Scope,ParamKey,ParamValue,SecretCipher,UpdatedBy) VALUES (@v0,@v1,@v2,@v3,@v4,@v5)",lot,scope,key,value,cipher,user);
        }

        // 证书摘要：主题、序列号、有效期。密码不对时只说明已保存。
        static string DescribeCertificate(byte[] data,string password)
        {
            X509Certificate2 cert=null;
            try{
                cert=new X509Certificate2(data,password,X509KeyStorageFlags.MachineKeySet);
                return cert.Subject+" · 序列号 "+cert.SerialNumber+" · 有效期至 "+cert.NotAfter.ToString("yyyy-MM-dd")+(cert.NotAfter<DateTime.Now?"（已过期）":"");
            }catch(CryptographicException){ return "已保存（"+data.Length+" 字节），无法用当前商户号打开"; }
            finally{ if(cert!=null)cert.Reset(); }
        }

        // 微信 API 证书：用商户号作密码试读，确认文件与商户匹配并返回有效期。只在内存中读取，不导入证书存储。
        static string CheckCertificate(Store db,string lot,string scope,ParamSpec f,byte[] data)
        {
            if(f.Key!="ApiCert"||!scope.StartsWith("merchant:",StringComparison.Ordinal))return null;
            var merchantNo=db.Scalar("SELECT MerchantNo FROM PP_Merchant WHERE LotCode=@v0 AND MerchantKey=@v1",lot,scope.Substring(9)) as string;
            X509Certificate2 cert=null;
            try{
                cert=new X509Certificate2(data,merchantNo,X509KeyStorageFlags.MachineKeySet);
                if(!cert.HasPrivateKey)throw new InputError(f.Label+"不含私钥，请上传 apiclient_cert.p12");
                if(cert.NotAfter<DateTime.Now)throw new InputError(f.Label+"已于 "+cert.NotAfter.ToString("yyyy-MM-dd")+" 过期");
                return "证书有效期至 "+cert.NotAfter.ToString("yyyy-MM-dd");
            }catch(CryptographicException){
                throw new InputError(f.Label+"无法读取：请确认文件为 .p12 且证书密码与商户号一致");
            }finally{ if(cert!=null)cert.Reset(); }
        }
    }
}
