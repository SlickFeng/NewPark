using System;
using System.Security.Cryptography;
using System.Text;

namespace ParkPay.Common
{
    // 支付商户密钥、开票密钥等敏感参数的加解密，缴费端与管理 API 共用（两个工程以链接方式引用本文件）。
    // 算法：AES-256-CBC 加密后用 HMAC-SHA256 签名（先加密后签名），签名同时覆盖“车场/范围/参数名”，密文不能挪用到其他商户或参数。
    // 主密钥 PARK_SECRET_KEY（Base64，解码后至少 32 字节）写在两个站点各自的 connectionStrings.config（或同名环境变量），两站须一致；
    // 不写入代码、脚本或数据库。更换主密钥后，已保存的密钥需在运营端重新填写。
    public static class SecretBox
    {
        public const string KeyName="PARK_SECRET_KEY";
        const string Prefix="v1:";
        const int IvSize=16,MacSize=32;

        // 未配置返回 null；格式不对抛 CryptographicException。
        public static byte[] ParseKey(string text)
        {
            if(string.IsNullOrWhiteSpace(text))return null;
            byte[] key;
            try{ key=Convert.FromBase64String(text.Trim()); }
            catch(FormatException){ throw new CryptographicException("PARK_SECRET_KEY 不是有效的 Base64"); }
            if(key.Length<32)throw new CryptographicException("PARK_SECRET_KEY 解码后至少需要 32 字节");
            return key;
        }

        public static string Context(string lot,string scope,string param)
        {
            return lot+"/"+scope+"/"+param;
        }

        public static string Seal(byte[] master,string context,byte[] plain)
        {
            if(master==null)throw new CryptographicException("未配置 PARK_SECRET_KEY");
            var iv=new byte[IvSize];
            using(var random=RandomNumberGenerator.Create())random.GetBytes(iv);
            byte[] cipher;
            using(var aes=Aes.Create()){
                aes.Mode=CipherMode.CBC; aes.Padding=PaddingMode.PKCS7;
                aes.Key=Derive(master,"enc"); aes.IV=iv;
                using(var encryptor=aes.CreateEncryptor())cipher=encryptor.TransformFinalBlock(plain,0,plain.Length);
            }
            var body=new byte[IvSize+cipher.Length+MacSize];
            Buffer.BlockCopy(iv,0,body,0,IvSize);
            Buffer.BlockCopy(cipher,0,body,IvSize,cipher.Length);
            Buffer.BlockCopy(Mac(master,context,body,IvSize+cipher.Length),0,body,IvSize+cipher.Length,MacSize);
            return Prefix+Convert.ToBase64String(body);
        }

        public static byte[] Open(byte[] master,string context,string text)
        {
            if(master==null)throw new CryptographicException("未配置 PARK_SECRET_KEY");
            if(text==null||!text.StartsWith(Prefix,StringComparison.Ordinal))throw new CryptographicException("密文格式无效");
            byte[] body;
            try{ body=Convert.FromBase64String(text.Substring(Prefix.Length)); }
            catch(FormatException){ throw new CryptographicException("密文格式无效"); }
            int length=body.Length-IvSize-MacSize;
            if(length<16||length%16!=0)throw new CryptographicException("密文格式无效");
            var expected=Mac(master,context,body,IvSize+length);
            int diff=0;
            for(int i=0;i<MacSize;i++)diff|=expected[i]^body[IvSize+length+i];
            if(diff!=0)throw new CryptographicException("密文校验失败：主密钥与保存时不一致，或数据已被改动");
            using(var aes=Aes.Create()){
                aes.Mode=CipherMode.CBC; aes.Padding=PaddingMode.PKCS7;
                aes.Key=Derive(master,"enc");
                var iv=new byte[IvSize]; Buffer.BlockCopy(body,0,iv,0,IvSize); aes.IV=iv;
                using(var decryptor=aes.CreateDecryptor())return decryptor.TransformFinalBlock(body,IvSize,length);
            }
        }

        static byte[] Derive(byte[] master,string purpose)
        {
            using(var h=new HMACSHA256(master))return h.ComputeHash(Encoding.UTF8.GetBytes("ParkPay.SecretBox/"+purpose));
        }

        static byte[] Mac(byte[] master,string context,byte[] body,int count)
        {
            using(var h=new HMACSHA256(Derive(master,"mac"))){
                var head=Encoding.UTF8.GetBytes(Prefix+context+"\n");
                h.TransformBlock(head,0,head.Length,null,0);
                h.TransformFinalBlock(body,0,count);
                return h.Hash;
            }
        }
    }
}
