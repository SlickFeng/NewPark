using System.Linq;
using System;
using System.Data.Common;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.ComponentModel;
using System.Security.Authentication;
using System.Web.Mvc;
using MySqlConnector;

namespace ParkPay.Management
{
    public sealed partial class AdminController
    {
        static int ProbeTimeout(int seconds)
        {
            return seconds<=0?15:Math.Min(seconds,60);
        }
        // Only change the server field. Passwords may contain punctuation.
        static readonly Regex HostPort=new Regex(@"^(?:tcp:)?(?<host>[a-zA-Z0-9.\-_]+)\s*[:,，：]\s*(?<port>\d+)$",RegexOptions.IgnoreCase);
        static int Port(Match match)
        {
            int number;
            if(!int.TryParse(match.Groups["port"].Value,out number)||number<1||number>65535)
                throw new InputError("数据库端口应在 1 到 65535 之间");
            return number;
        }
        static string SavedConnection(string lot,string cipher)
        {
            try {
                var value=string.IsNullOrEmpty(cipher)?ParkConnections.Get("PARK_DB_"+lot):Unseal(lot,cipher);
                if(!string.IsNullOrWhiteSpace(value))return value;
            } catch(CryptographicException){} catch(FormatException){}
            throw new InputError("无法读取已保存的连接，请重新填写");
        }

        // The management database remains independent of the selected parking provider.
        static DbConnection LotConnection(string type,string connection,bool probe=false)
        {
            if(string.IsNullOrWhiteSpace(connection)||connection.Length>3000)throw new InputError("连接字符串为空或过长");
            try {
                string name;
                DbConnection result;
                if(type=="mysql"){
                    var b=new MySqlConnectionStringBuilder(connection);
                    var target=HostPort.Match(b.Server.Trim());
                    if(target.Success){
                        uint port=(uint)Port(target);
                        if(b.ContainsKey("Port") && b.Port!=port)throw new InputError("Server 和 Port 中的端口不一致");
                        b.Server=target.Groups["host"].Value;
                        b.Port=port;
                    }
                    if(string.IsNullOrWhiteSpace(b.Server)||string.IsNullOrWhiteSpace(b.UserID)||b.AllowLoadLocalInfile
                        ||b.ConnectionProtocol!=MySqlConnectionProtocol.Sockets || !string.IsNullOrEmpty(b.CertificateFile))
                        throw new InputError("请使用 MySQL TCP 地址及独立数据库账号，禁用本地文件导入");
                    name=b.Database;
                    if(probe){b.ConnectionTimeout=(uint)ProbeTimeout((int)b.ConnectionTimeout);b.Pooling=false;}
                    result=new MySqlConnection(b.ConnectionString);
                }else if(type=="sqlserver"){
                    var b=new SqlConnectionStringBuilder(connection);
                    var target=HostPort.Match(b.DataSource.Trim());
                    if(target.Success)b.DataSource="tcp:"+target.Groups["host"].Value+","+Port(target);
                    if(b.IntegratedSecurity || string.IsNullOrWhiteSpace(b.UserID)||string.IsNullOrWhiteSpace(b.DataSource)
                        ||!string.IsNullOrEmpty(b.AttachDBFilename)||b.UserInstance)
                        throw new InputError("请指定 SQL Server 地址和独立 SQL 登录账号");
                    name=b.InitialCatalog;
                    if(probe){b.ConnectTimeout=ProbeTimeout(b.ConnectTimeout);b.Pooling=false;}
                    result=new SqlConnection(b.ConnectionString);
                }else throw new InputError("请选择数据库类型");
                if(string.IsNullOrWhiteSpace(name)||name.Trim().Equals("parkmanage",StringComparison.OrdinalIgnoreCase)){
                    result.Dispose();
                    throw new InputError("请指定停车场业务库，不能使用运营库");
                }
                return result;
            } catch(InputError){throw;}
            catch(Exception){throw new InputError("连接格式与所选数据库类型不匹配，请核对示例");}
        }

        static string Seal(string lot,string type,string connection)
        {
            using(var db=LotConnection(type,connection)){
                var bytes=Encoding.UTF8.GetBytes(connection);
                var cipher=Convert.ToBase64String(ProtectedData.Protect(bytes,Entropy(lot),DataProtectionScope.CurrentUser));
                if(cipher.Length>8000)throw new InputError("连接字符串过长");
                return cipher;
            }
        }

        ActionResult Probe(Store store,string user)
        {
            var lot=(Request.Form["LotCode"]??"").Trim();
            var type=Request.Form["DatabaseType"];
            var text=(Request.Unvalidated.Form["ConnectionString"]??"").Trim();
            if(text.Length==0){
                var row=store.Rows("SELECT LotCode,DatabaseType,ConnectionCipher FROM PP_Lot WHERE LotCode=@v0 AND LotCode IN ("+Scope("@v1")+")",lot,user).SingleOrDefault();
                if(row==null||!object.Equals(row["LotCode"],lot)||!object.Equals(row["DatabaseType"],type))
                    return Fail(400,"请填写所选类型的连接字符串");
                text=SavedConnection(lot,row["ConnectionCipher"] as string);
                if(Request.Form["op"]=="read"){
                    Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
                    Response.Cache.SetNoStore();
                    return Json(new {connectionString=text});
                }
            }
            bool opened=false;
            var timer=System.Diagnostics.Stopwatch.StartNew();
            try {
                using(var db=LotConnection(type,text,true)){
                    db.Open();
                    opened=true;
                    using(var cmd=db.CreateCommand()){
                        cmd.CommandTimeout=5;
                        cmd.CommandText="SELECT 1";
                        if(Convert.ToInt32(cmd.ExecuteScalar())!=1)return Fail(400,"数据库查询未通过");
                    }
                }
                return Json(new {ok=true});
            }catch(InputError){throw;}
            catch(Exception error){
                var description=ExplainConnection(type,error,opened);
                return Fail(400,description+"（耗时 "+timer.Elapsed.TotalSeconds.ToString("0.0")+" 秒）");
            }
        }

        // Do not return the provider's raw message: it can contain login and server details.
        static string ExplainConnection(string type,Exception error,bool opened)
        {
            var sql=error as SqlException;
            var mysql=error as MySqlException;
            int code=sql!=null?sql.Number:mysql!=null?(int)mysql.Number:0;
            var prefix=(type=="mysql"?"MySQL":"SQL Server")+(code==0?"":" "+code)+" · ";
            if(opened)return prefix+"已连上数据库，但 SELECT 1 验证失败";
            switch(code){
                case 18456:case 18452:case 1045:return prefix+"服务器拒绝登录。请核对账号、密码和该账号允许的登录方式及来源";
                case 4060:case 916:case 1044:return prefix+"账号无法打开指定数据库。请核对库名及该账号的访问权限";
                case 1049:return prefix+"指定的数据库不存在，请核对 Database";
                case 1130:return prefix+"MySQL 不允许从当前运营服务器登录";
                case 1040:return prefix+"服务器连接数已达到上限";
                case 18487:case 18488:return prefix+"数据库密码已过期或需要修改";
            }
            int native=code;
            bool handshake=false,tls=false;
            for(var e=error;e!=null;e=e.InnerException){
                var w=e as Win32Exception;
                if(w!=null)native=w.NativeErrorCode;
                const int untrustedRoot=unchecked((int)0x80090325);
                if(code==untrustedRoot||native==untrustedRoot||e.HResult==untrustedRoot)
                    return prefix+"运营 API 所在电脑不信任数据库证书的颁发机构。请核实 SQL Server 证书，并在 API 主机配置信任链。尚未验证账号密码";
                if(e is AuthenticationException||Regex.IsMatch(e.Message,@"SSL|TLS|certificate|证书",RegexOptions.IgnoreCase))
                    tls=true;
                if(Regex.IsMatch(e.Message,@"pre-login|登录前|握手",RegexOptions.IgnoreCase))handshake=true;
                if(Regex.IsMatch(e.Message,@"public key retrieval|RSA public key",RegexOptions.IgnoreCase))
                    return prefix+"MySQL 身份验证需要安全连接，请检查 TLS 配置";
            }
            var detail=prefix+(native==code||native==0?"":"系统码 "+native+" · ");
            if(tls)return detail+"加密握手或证书验证失败，请检查证书信任链、域名和服务端 TLS 支持";
            if(handshake)return detail+"数据库登录前握手失败。请核对目标端口是否为数据库服务及 TLS 兼容性";
            switch(native){
                case 11001:case 11004:return detail+"无法解析数据库主机名，请核对域名与运营服务器的 DNS";
                case 10061:return detail+"目标拒绝连接，请确认服务已启动并监听指定 TCP 端口";
                case 10054:return detail+"连接被远端重置，请检查网络及数据库服务日志";
                case 10060:case 258:case -2:return detail+"连接超时，请确认运营 API 所在机器可访问云端端口，并核对来源 IP 白名单";
                case 26:case 53:case 2:case 40:return detail+"找不到服务器或实例，请尝试 Server=tcp:主机名,端口 并核对云端端口是否开放";
            }
            if(error is TimeoutException||code==-2||Regex.IsMatch(error.Message,@"timeout|timed out|超时",RegexOptions.IgnoreCase))
                return detail+"连接超时，请检查运营服务器到云端数据库的网络和端口";
            return detail+"未能建立连接（"+error.GetBaseException().GetType().Name+"），请核对数据库类型、端口及数据库服务日志";
        }
    }
}

