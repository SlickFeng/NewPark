using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace ParkPay.Management
{
    public sealed partial class AdminController
    {
        static readonly Dictionary<string,int> Limits=new Dictionary<string,int>{
            {"LotCode",32},{"DisplayName",100},{"AccountName",128},{"City",50},{"AddressText",200},
            {"ServicePhone",32},{"HostName",253},{"ChannelCode",24},{"MerchantKey",32},{"MerchantNo",80},
            {"TerminalNo",64},{"CredentialRef",160},{"SellerName",160},{"TaxNo",40},{"ProviderCode",24},
            {"NetworkCode",40},{"UnitCode",100}
        };
        object Field(string field,string module){
            var value=(Request.Form[field]??"").Trim();
            if(field=="DatabaseRef")return "PARK_DB_"+(Request.Form["LotCode"]??"").Trim();
            if(field=="AccountRole")return "manager";
            if(value.Length==0){
                if(new[]{"AddressText","ServicePhone","GraceMinutes","TerminalNo"}.Contains(field))return null;
                throw new InputError("请填写所有必填项");
            }
            int limit;
            if(Limits.TryGetValue(field,out limit) && value.Length>limit || module=="channels"&&field=="DisplayName"&&value.Length>64)
                throw new InputError("输入内容过长");
            if(Regex.IsMatch(value,@"[\x00-\x1f]"))throw new InputError("包含无效字符");
            switch(field){
                case "LotCode":case "MerchantKey":case "ChannelCode":
                    if(!Regex.IsMatch(value,@"^[a-zA-Z0-9_]+$"))throw new InputError("编码仅可使用英文字母、数字和下划线");
                    break;
                case "CredentialRef":
                    if(!Regex.IsMatch(value,@"^[A-Z][A-Z0-9_]{2,159}$"))throw new InputError("凭据引用请填大写环境变量名，不能填写密钥");
                    break;
                case "HostName":
                    if(Uri.CheckHostName(value)!=UriHostNameType.Dns || !value.Contains(".") || value.EndsWith(".") || !Regex.IsMatch(value,"^[A-Za-z0-9.-]+$"))
                        throw new InputError("请填写完整域名，不含协议、路径或端口");
                    return value.ToLowerInvariant();
                case "StatDay":return Day(value);
                case "DirectEnabled":case "AdsEnabled":case "CardEnabled":case "Enabled":case "MonthlyEnabled":
                    if(value!="0"&&value!="1")throw new InputError("状态无效");
                    return int.Parse(value);
                case "GraceMinutes":case "Clicks":case "Impressions":
                    long number;
                    if(!long.TryParse(value,out number)||number<0||field=="GraceMinutes"&&number>int.MaxValue)
                        throw new InputError("请输入有效的非负整数");
                    return number;
                case "Revenue":
                    decimal revenue;
                    if(!decimal.TryParse(value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out revenue)
                        ||decimal.Round(revenue,4)!=revenue || revenue>=100000000000000m)
                        throw new InputError("收益最多保留四位小数");
                    return revenue;
                case "Wallet":if(value!="wechat"&&value!="alipay")throw new InputError("钱包无效");break;
                case "Placement":if(value!="home"&&value!="success")throw new InputError("广告位置无效");break;
            }
            return value;
        }
        void Save(Store db,Module m,string user,string module){
            var op=Request.Form["op"];
            bool remove=op=="remove" && module=="routes";
            if(!remove && op!="create" && op!="update")throw new InputError("操作无效");
            var fields=remove?m.Keys:m.Columns;
            var values=fields.ToDictionary(c=>c,c=>Field(c,module));
            string lot=m.Global?null:(string)values["LotCode"];
            bool newLot=module=="lots"&&op=="create";
            if(!m.Global && !newLot){
                var code=db.Scalar("SELECT LotCode FROM PP_LotGrant WHERE LotCode=@v0 AND AccountName=@v1",lot,user);
                if(!object.Equals(code,lot))throw new InputError("无此停车场权限");
            }
            if(module=="accounts"){
                var role=db.Scalar("SELECT AccountRole FROM PP_Account WHERE AccountName=@v0",values["AccountName"]);
                if(op!="create" && (!object.Equals(role,"manager") || !object.Equals(db.Scalar("SELECT LotCode FROM PP_Account WHERE AccountName=@v0",values["AccountName"]),lot)))throw new InputError("仅可管理负责人账号");
            }
            if(module=="accounts"){
                var password=Request.Unvalidated.Form["NewPassword"]??"";
                if(password.Length>0 || op=="create"){
                    if(password.Length<10||password.Length>128||string.IsNullOrWhiteSpace(password))throw new InputError("密码需为 10 至 128 个字符");
                    values.Add("PasswordHash",Password(password,RandomBytes(16)));
                }
                values.Add("SessionStamp",Guid.NewGuid().ToString("N"));
                fields=values.Keys.ToArray();
            }
            if(module=="lots"){
                var connection=(Request.Unvalidated.Form["ConnectionString"]??"").Trim();
                if(connection.Length>0){
                    values.Add("ConnectionCipher",Seal(lot,(string)values["DatabaseType"],connection));
                    fields=values.Keys.ToArray();
                }else if(newLot||!object.Equals(db.Scalar("SELECT DatabaseType FROM PP_Lot WHERE LotCode=@v0",lot),values["DatabaseType"]))
                    throw new InputError("新增停车场或切换数据库类型时必须填写连接字符串");
            }
            if(module=="routes"&&!remove){
                var channel=db.Scalar("SELECT ChannelCode FROM PP_Merchant WHERE LotCode=@v0 AND MerchantKey=@v1 AND Enabled=1",lot,values["MerchantKey"]) as string;
                if(channel==null)throw new InputError("请选择当前停车场已启用的商户");
                ParamSchema schema;
                if(ParamSchemas.TryGetValue("channel:"+channel,out schema) && !schema.Wallets.Contains((string)values["Wallet"]))
                    throw new InputError(schema.Title+"商户不支持"+((string)values["Wallet"]=="alipay"?"支付宝":"微信")+"扫码");
            }
            if(module=="merchants" && op=="update" && db.Scalar("SELECT 1 FROM PP_Merchant WHERE LotCode=@v0 AND MerchantKey=@v1 AND ChannelCode<>@v2",lot,values["MerchantKey"],values["ChannelCode"])!=null)
                throw new InputError("商户创建后不能更换渠道，请新增商户");
            if(module=="merchants" && op=="update" && db.Scalar("SELECT Wallet FROM PP_PayRoute WHERE LotCode=@v0 AND MerchantKey=@v1",lot,values["MerchantKey"])!=null)
                throw new InputError("请先移除或切换关联的支付路由，再调整商户");
            if(module=="income" && (long)values["Clicks"]>(long)values["Impressions"])throw new InputError("点击量不能大于曝光量");
            Func<string,string> parameter=c=>"@v"+Array.IndexOf(fields,c);
            string where=" WHERE "+string.Join(" AND ",m.Keys.Select(k=>k+"="+parameter(k)));
            string sql;
            if(remove)sql="DELETE FROM "+m.Table+where;
            else if(op=="create")
                sql="INSERT INTO "+m.Table+" ("+string.Join(",",fields)+") VALUES ("+string.Join(",",fields.Select(parameter))+")";
            else {
                var update=fields.Except(m.Keys).ToArray();
                if(update.Length==0)throw new InputError("此记录不能修改");
                sql="UPDATE "+m.Table+" SET "+string.Join(",",update.Select(c=>c+"="+parameter(c)))+where;
            }
            if(db.Exec(sql,fields.Select(c=>values[c]).ToArray())!=1)throw new InputError("记录已变更或不存在，请刷新");
            if(newLot)db.Exec("INSERT INTO PP_LotGrant (LotCode,AccountName) VALUES (@v0,@v1)",lot,user);
            string target=string.Join("/",m.Keys.Select(k=>values[k] is DateTime?((DateTime)values[k]).ToString("yyyy-MM-dd"):values[k].ToString()));
            db.Exec("INSERT INTO PP_Audit(EventId,AccountName,LotCode,ActionCode,TargetRef) VALUES (@v0,@v1,@v2,@v3,@v4)",
                Guid.NewGuid().ToString("N"),user,lot,module+"."+op,target.Substring(0,Math.Min(100,target.Length)));
        }
    }
}

