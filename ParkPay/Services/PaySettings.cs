using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Security.Cryptography;
using System.Text;
using ParkPay.Common;

namespace ParkPay
{
    // 某车场某支付方式（wechat/alipay）实际使用的收款商户及参数，均来自运营端配置：
    // 支付路由 PP_PayRoute → 商户 PP_Merchant（须启用）→ 参数 PP_LotParam（范围 merchant:商户编码）。
    // 密钥类参数用 PARK_SECRET_KEY 解密后只保存在内存中，不写日志、不输出到页面。
    public sealed class MerchantSettings
    {
        public string LotCode, Wallet, MerchantKey, ChannelCode, MerchantNo, TerminalNo;
        public readonly Dictionary<string,string> Values=new Dictionary<string,string>();
        public readonly Dictionary<string,byte[]> Secrets=new Dictionary<string,byte[]>();

        public string Text(string key)
        {
            string value;
            if(Values.TryGetValue(key,out value))return value;
            byte[] secret;
            return Secrets.TryGetValue(key,out secret)?Encoding.UTF8.GetString(secret):null;
        }
    }

    public sealed class PaySettingsException : Exception
    {
        public PaySettingsException(string message):base(message){}
    }

    public static class PaySettings
    {
        // 未配置路由或商户未启用返回 null；密钥无法解密时抛 PaySettingsException（主密钥不一致或数据被改动）。
        public static MerchantSettings Load(string connection,string lot,string wallet)
        {
            if(wallet!="wechat"&&wallet!="alipay")throw new ArgumentException("wallet");
            using(var db=new System.Data.SqlClient.SqlConnection(connection)){
                db.Open();
                MerchantSettings settings;
                using(var cmd=Command(db,@"SELECT m.MerchantKey,m.ChannelCode,m.MerchantNo,m.TerminalNo
                    FROM PP_PayRoute r JOIN PP_Merchant m ON m.LotCode=r.LotCode AND m.MerchantKey=r.MerchantKey
                    JOIN PP_Lot l ON l.LotCode=r.LotCode
                    WHERE r.LotCode=@lot AND r.Wallet=@wallet AND m.Enabled=1 AND l.Enabled=1","@lot",lot,"@wallet",wallet))
                using(var r=cmd.ExecuteReader()){
                    if(!r.Read())return null;
                    settings=new MerchantSettings{LotCode=lot,Wallet=wallet,MerchantKey=r.GetString(0),ChannelCode=r.GetString(1),
                        MerchantNo=r.GetString(2),TerminalNo=r.IsDBNull(3)?null:r.GetString(3)};
                }
                var scope="merchant:"+settings.MerchantKey;
                byte[] key=null;
                using(var cmd=Command(db,"SELECT ParamKey,ParamValue,SecretCipher FROM PP_LotParam WHERE LotCode=@lot AND Scope=@scope","@lot",lot,"@scope",scope))
                using(var r=cmd.ExecuteReader()){
                    while(r.Read()){
                        var name=r.GetString(0);
                        if(!r.IsDBNull(1)){ settings.Values[name]=r.GetString(1); continue; }
                        if(r.IsDBNull(2))continue;
                        try{
                            if(key==null)key=SecretBox.ParseKey(ParkConnections.Get(SecretBox.KeyName));
                            settings.Secrets[name]=SecretBox.Open(key,SecretBox.Context(lot,scope,name),r.GetString(2));
                        }catch(CryptographicException){
                            throw new PaySettingsException("商户参数 "+name+" 无法解密，请核对两个站点的 PARK_SECRET_KEY 是否一致");
                        }
                    }
                }
                return settings;
            }
        }

        // 本场已配置收款商户（路由存在且商户、车场均启用）的支付方式，不读取参数。
        public static List<string> Wallets(string connection,string lot)
        {
            var list=new List<string>();
            using(var db=new System.Data.SqlClient.SqlConnection(connection)){
                db.Open();
                using(var cmd=Command(db,@"SELECT r.Wallet FROM PP_PayRoute r JOIN PP_Merchant m ON m.LotCode=r.LotCode AND m.MerchantKey=r.MerchantKey
                    JOIN PP_Lot l ON l.LotCode=r.LotCode WHERE r.LotCode=@lot AND m.Enabled=1 AND l.Enabled=1","@lot",lot))
                using(var r=cmd.ExecuteReader()) while(r.Read())list.Add(r.GetString(0));
            }
            return list;
        }

        static DbCommand Command(DbConnection db,string sql,params object[] pairs)
        {
            var cmd=db.CreateCommand();
            cmd.CommandTimeout=5;
            cmd.CommandText=sql;
            for(int i=0;i<pairs.Length;i+=2){
                var p=cmd.CreateParameter(); p.ParameterName=(string)pairs[i]; p.Value=pairs[i+1]??DBNull.Value; cmd.Parameters.Add(p);
            }
            return cmd;
        }
    }
}
