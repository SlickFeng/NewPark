using System;
using System.Data.Common;

namespace ParkPay
{
    // Reads domain bindings from the management database (parkmanage). Parameterized SQL only, no stored procedures.
    sealed class ManagementLotSource : ILotSource
    {
        readonly string connection;
        public ManagementLotSource(string connection){this.connection=connection;}

        static DbConnection Connect(string connection)
        {
            // 运营库 parkmanage 固定为 SQL Server（云端 2008 R2）。
            return new System.Data.SqlClient.SqlConnection(connection);
        }

        public LotSite FindByHost(string host)
        {
            using(var db=Connect(connection))
            using(var cmd=db.CreateCommand())
            {
                cmd.CommandTimeout=5;
                cmd.CommandText=@"SELECT l.LotCode,l.DisplayName,l.City,l.ServicePhone,l.GraceMinutes,
                    l.DirectEnabled,l.AdsEnabled,l.CardEnabled,l.MonthlyEnabled,i.SellerName
                    FROM PP_LotDomain d JOIN PP_Lot l ON l.LotCode=d.LotCode
                    LEFT JOIN PP_InvoiceProfile i ON i.LotCode=l.LotCode AND i.Enabled=1
                    WHERE d.HostName=@host AND d.Enabled=1 AND l.Enabled=1";
                var p=cmd.CreateParameter(); p.ParameterName="@host"; p.Value=host; cmd.Parameters.Add(p);
                db.Open();
                using(var r=cmd.ExecuteReader())
                {
                    if(!r.Read())return null;
                    var site=new LotSite{
                        LotCode=r.GetString(0), DisplayName=r.GetString(1), City=r.GetString(2),
                        ServicePhone=r.IsDBNull(3)?null:r.GetString(3),
                        GraceMinutes=r.IsDBNull(4)?(int?)null:Convert.ToInt32(r[4]),
                        DirectEnabled=Convert.ToInt32(r[5])==1, AdsEnabled=Convert.ToInt32(r[6])==1,
                        CardEnabled=Convert.ToInt32(r[7])==1, MonthlyEnabled=Convert.ToInt32(r[8])==1,
                        InvoiceEnabled=!r.IsDBNull(9), SellerName=r.IsDBNull(9)?null:r.GetString(9)
                    };
                    // HostName is the primary key, so there should be only one row; on anomalies reject rather than guess.
                    return r.Read()?null:site;
                }
            }
        }
    }
}
