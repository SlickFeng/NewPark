using System;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Web;
using System.Web.Caching;
using System.Web.Mvc;

namespace ParkPay.Management
{
    public sealed partial class AdminController
    {
        const string Cookie="ParkPayOps";
        sealed class LoginSession { public string Name, Stamp; }
        static byte[] RandomBytes(int length){
            var bytes=new byte[length];
            using(var rng=RandomNumberGenerator.Create())rng.GetBytes(bytes);
            return bytes;
        }
        static string Password(string password,byte[] salt){
            using(var kdf=new Rfc2898DeriveBytes(password,salt,1300000))
                return Convert.ToBase64String(salt)+"."+Convert.ToBase64String(kdf.GetBytes(20));
        }
        static bool Matches(string input,string encoded){
            if(string.IsNullOrEmpty(encoded)||input.Length>128)return false;
            var actual=Password(input,Convert.FromBase64String(encoded.Split('.')[0]));
            if(actual.Length!=encoded.Length)return false;
            int diff=0;
            for(int i=0;i<encoded.Length;i++)diff|=actual[i]^encoded[i];
            return diff==0;
        }
        const string Allowed=@"a.Enabled=1 AND (a.AccountRole='operator' OR
            (a.AccountRole='manager' AND EXISTS (SELECT 1 FROM PP_Lot l WHERE l.LotCode=a.LotCode AND l.Enabled=1)))";
        static string Scope(string param){
            return @"SELECT g.LotCode FROM PP_LotGrant g JOIN PP_Account a ON a.AccountName=g.AccountName
                WHERE a.AccountName="+param+" AND a.Enabled=1 AND a.AccountRole='operator' UNION SELECT a.LotCode FROM PP_Account a WHERE a.AccountName="+param+" AND a.AccountRole='manager' AND "+Allowed;
        }
        string SessionKey(){return "pp:session:"+(Request.Cookies[Cookie]==null?"":Request.Cookies[Cookie].Value);}
        string SessionActor(){
            var login=HttpRuntime.Cache[SessionKey()] as LoginSession;
            if(login==null)return null;
            using(var db=Connect(ParkConnections.Get("PARK_MANAGE_DB"))){
                db.Open();
                var current=new Store(db,null).Scalar("SELECT a.SessionStamp FROM PP_Account a WHERE a.AccountName=@v0 AND "+Allowed,login.Name);
                return object.Equals(current,login.Stamp)?login.Name:null;
            }
        }
        [HttpPost]
        public ActionResult Access(string command){
            if(!ValidHost() || Request.Headers["X-ParkPay"]!="manage"||Request.Headers["Sec-Fetch-Site"]=="cross-site")return Fail(403,"请求来源无效");
            if(command=="logout"){
                HttpRuntime.Cache.Remove(SessionKey());
                Response.Cookies.Add(new HttpCookie(Cookie,""){Expires=DateTime.UtcNow.AddDays(-1),Path="/",HttpOnly=true,Secure=Request.IsSecureConnection});
                return Json(new {ok=true});
            }
            if(command=="password")return ChangePassword();
            if(command!="login")return HttpNotFound();
            var user=(Request.Form["user"]??"").Trim();
            var password=Request.Unvalidated.Form["password"]??"";
            if(user.Length==0||user.Length>128||password.Length==0||password.Length>128)return Fail(400,"请检查账号和密码");
            string bucket="pp:attempt:"+user.ToUpperInvariant();
            int attempts=(int?)HttpRuntime.Cache[bucket]??0;
            if(attempts>=8)return Fail(429,"登录失败次数过多，请稍后再试");
            HttpRuntime.Cache.Insert(bucket,attempts+1,null,DateTime.Now.AddMinutes(5),Cache.NoSlidingExpiration);
            using(var db=Connect(ParkConnections.Get("PARK_MANAGE_DB"))){
                db.Open();
                var row=new Store(db,null).Rows("SELECT a.AccountName,a.PasswordHash,a.SessionStamp FROM PP_Account a WHERE a.AccountName=@v0 AND "+Allowed,user).SingleOrDefault();
                if(row==null||row["SessionStamp"]==null||!Matches(password,row["PasswordHash"] as string))
                    return Fail(401,"账号密码不正确，或账号、停车场已停用");
                HttpRuntime.Cache.Remove(bucket);
                HttpRuntime.Cache.Remove(SessionKey());
                var token=HttpServerUtility.UrlTokenEncode(RandomBytes(32));
                HttpRuntime.Cache.Insert("pp:session:"+token,new LoginSession{Name=(string)row["AccountName"],Stamp=(string)row["SessionStamp"]},
                    null,DateTime.Now.AddHours(8),Cache.NoSlidingExpiration);
                Response.Cookies.Add(new HttpCookie(Cookie,token){HttpOnly=true,Path="/",Secure=Request.IsSecureConnection});
                return Json(new {ok=true});
            }
        }

        // 修改本人密码：核对原密码，更新哈希与会话戳。其他会话随之失效，当前会话保持登录。
        ActionResult ChangePassword(){
            var login=HttpRuntime.Cache[SessionKey()] as LoginSession;
            var user=SessionActor();
            if(login==null||string.IsNullOrEmpty(user))return Fail(401,"请登录");
            var current=Request.Unvalidated.Form["current"]??"";
            var next=Request.Unvalidated.Form["next"]??"";
            if(current.Length==0||current.Length>128)return Fail(400,"请输入原密码");
            if(next.Length<10||next.Length>128||string.IsNullOrWhiteSpace(next))return Fail(400,"新密码需为 10 至 128 个字符");
            if(next==current)return Fail(400,"新密码不能与原密码相同");
            string bucket="pp:password:"+user.ToUpperInvariant();
            int attempts=(int?)HttpRuntime.Cache[bucket]??0;
            if(attempts>=5)return Fail(429,"原密码错误次数过多，请稍后再试");
            using(var db=Connect(ParkConnections.Get("PARK_MANAGE_DB"))){
                db.Open();
                using(var tx=db.BeginTransaction()){
                    var store=new Store(db,tx);
                    var row=store.Rows("SELECT a.PasswordHash,a.LotCode FROM PP_Account a WHERE a.AccountName=@v0 AND "+Allowed,user).SingleOrDefault();
                    if(row==null)return Fail(401,"请登录");
                    if(!Matches(current,row["PasswordHash"] as string)){
                        HttpRuntime.Cache.Insert(bucket,attempts+1,null,DateTime.Now.AddMinutes(10),Cache.NoSlidingExpiration);
                        return Fail(400,"原密码不正确");
                    }
                    var stamp=Guid.NewGuid().ToString("N");
                    store.Exec("UPDATE PP_Account SET PasswordHash=@v0,SessionStamp=@v1 WHERE AccountName=@v2",Password(next,RandomBytes(16)),stamp,user);
                    store.Exec("INSERT INTO PP_Audit(EventId,AccountName,LotCode,ActionCode,TargetRef) VALUES (@v0,@v1,@v2,@v3,@v4)",
                        Guid.NewGuid().ToString("N"),user,row["LotCode"],"password.update",user.Length>100?user.Substring(0,100):user);
                    tx.Commit();
                    HttpRuntime.Cache.Remove(bucket);
                    login.Stamp=stamp;
                }
            }
            return Json(new {ok=true});
        }

        static byte[] Entropy(string lot){return Encoding.UTF8.GetBytes("ParkPay.Database."+lot);}
        static string Unseal(string lot,string cipher){
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(cipher),Entropy(lot),DataProtectionScope.CurrentUser));
        }
    }
}

