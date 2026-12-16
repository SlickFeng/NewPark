using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ParkPay
{
    public sealed class LotDataException : Exception
    {
        public LotDataException(string message):base(message){}
        public LotDataException(string message,Exception inner):base(message,inner){}
    }

    // 车场库连接：与管理 API 相同的来源。PP_Lot.ConnectionCipher 有值时用本机 DPAPI 解密（运营端保存的连接），
    // 否则读本站 connectionStrings.config 中的 PARK_DB_ 加车场编码。目前只支持 SQL Server 车场库。
    // 注意：DPAPI 密文只能由保存它的 Windows 账号解开；缴费端与管理 API 用不同应用池账号时，须改用服务器变量。
    static class LotDatabase
    {
        public static SqlConnection Open(string manage,string lot)
        {
            string type,cipher;
            using(var db=new SqlConnection(manage))
            using(var cmd=db.CreateCommand()){
                cmd.CommandTimeout=5;
                cmd.CommandText="SELECT DatabaseType,ConnectionCipher FROM PP_Lot WHERE LotCode=@lot AND Enabled=1";
                cmd.Parameters.AddWithValue("@lot",lot);
                db.Open();
                using(var r=cmd.ExecuteReader()){
                    if(!r.Read())throw new LotDataException("停车场已停用");
                    type=r.GetString(0); cipher=r.IsDBNull(1)?null:r.GetString(1);
                }
            }
            if(type!="sqlserver")throw new LotDataException("本场数据库类型暂不支持在线缴费");
            string connection;
            try{
                connection=cipher!=null
                    ?Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(cipher),Encoding.UTF8.GetBytes("ParkPay.Database."+lot),DataProtectionScope.CurrentUser))
                    :ParkConnections.Get("PARK_DB_"+lot);
            }catch(CryptographicException e){ throw new LotDataException("无法读取本场数据库连接",e); }
            catch(FormatException e){ throw new LotDataException("无法读取本场数据库连接",e); }
            if(string.IsNullOrWhiteSpace(connection))throw new LotDataException("本场未配置数据库连接");
            var b=new SqlConnectionStringBuilder(connection){ConnectTimeout=8};
            var conn=new SqlConnection(b.ConnectionString);
            conn.Open();
            return conn;
        }

        public static SqlCommand Command(SqlConnection db,SqlTransaction tx,string sql,params object[] values)
        {
            var cmd=db.CreateCommand();
            cmd.Transaction=tx; cmd.CommandTimeout=15; cmd.CommandText=sql;
            for(int i=0;i<values.Length;i++)cmd.Parameters.AddWithValue("@v"+i,values[i]??DBNull.Value);
            return cmd;
        }

        public static Dictionary<string,object> Row(SqlConnection db,SqlTransaction tx,string sql,params object[] values)
        {
            using(var cmd=Command(db,tx,sql,values))
            using(var r=cmd.ExecuteReader()){
                if(!r.Read())return null;
                var row=new Dictionary<string,object>(StringComparer.OrdinalIgnoreCase);
                for(int i=0;i<r.FieldCount;i++)row[r.GetName(i)]=r.IsDBNull(i)?null:r.GetValue(i);
                return row;
            }
        }

        public static int Exec(SqlConnection db,SqlTransaction tx,string sql,params object[] values)
        {
            using(var cmd=Command(db,tx,sql,values))return cmd.ExecuteNonQuery();
        }

        public static object Scalar(SqlConnection db,SqlTransaction tx,string sql,params object[] values)
        {
            using(var cmd=Command(db,tx,sql,values))return cmd.ExecuteScalar();
        }

        // 旧实体按属性名接收数据库列（不区分大小写）；日期写成文本（旧实体多为 string）。
        public static T Fill<T>(Dictionary<string,object> row) where T:new()
        {
            var target=new T();
            foreach(var p in typeof(T).GetProperties()){
                object value;
                if(!p.CanWrite||!row.TryGetValue(p.Name,out value)||value==null)continue;
                var type=Nullable.GetUnderlyingType(p.PropertyType)??p.PropertyType;
                object converted;
                if(type==typeof(string))converted=value is DateTime?((DateTime)value).ToString("yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture):Convert.ToString(value,CultureInfo.InvariantCulture).Trim();
                else if(type==typeof(object))converted=value;
                else if(type==typeof(DateTime))converted=value is DateTime?value:Convert.ToDateTime(value,CultureInfo.InvariantCulture);
                else converted=Convert.ChangeType(value,type,CultureInfo.InvariantCulture);
                p.SetValue(target,converted,null);
            }
            return target;
        }
    }
}
