using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Globalization;
using System.Linq;

namespace ParkPay.Management
{
    public sealed class Report
    {
        public readonly string Key, Title, Table, Id, Stamp, Amount, Plate, Detail, Label;
        private Report(string key,string title,string table,string id,string stamp,string amount,string plate,string detail,string label)
        {
            Key=key; Title=title; Table=table; Id=id; Stamp=stamp; Amount=amount;
            Plate=plate; Detail=detail; Label=label;
        }
        public static readonly Report[] All = {
            new Report("pay","移动支付","BB_YiDongZhiFu","ID","t_JieSuanShiJian","f_JinE","s_ChePai","s_ShouFeiFangShi","收费方式"),
            new Report("card","长期卡收费","DATA_LONGFEE","ID_SN","OCCUR_DATE","FEE","LICENCE","CLOSE_DATE","有效期至"),
            new Report("invoice","电子发票","bb_dianziliushui","Idsn","shijian","jine","cphao","spmc","商品名称")
        };
        public sealed class Row
        {
            public string Id, Stamp, Plate, Detail, Amount;
        }
        public int Count;
        public decimal Total;
        public List<Row> Rows = new List<Row>();

        public static string Mask(string text)
        {
            var s = text.Trim();
            return s.Length < 6 ? "•••" : s.Substring(0,2)+"•••"+s.Substring(s.Length-2);
        }

        // Identifiers are fixed by All. Only dates and row bounds are parameters.
        public static Report Read(DbConnection db, string key, DateTime? start, DateTime? until, int page, bool summary)
        {
            var r = (Report)All.Single(x=>x.Key==key).MemberwiseClone();
            r.Rows = new List<Row>();
            using(var cmd=db.CreateCommand())
            {
                string source=" FROM "+r.Table+" WHERE 1=1";
                if(start.HasValue){ source+=" AND "+r.Stamp+">=@start"; Add(cmd,"@start",start.Value); }
                if(until.HasValue){ source+=" AND "+r.Stamp+"<@until"; Add(cmd,"@until",until.Value); }
                cmd.CommandText="SELECT COUNT(*),SUM(CAST("+r.Amount+" AS DECIMAL(19,2)))"+source;
                using(var reader=cmd.ExecuteReader())
                {
                    reader.Read();
                    r.Count=Convert.ToInt32(reader[0]);
                    r.Total=reader.IsDBNull(1)?0:Convert.ToDecimal(reader[1]);
                }
                if(summary) return r;
                // ROW_NUMBER is available on both SQL Server 2008 R2 and MySQL 8.
                cmd.CommandText="SELECT * FROM (SELECT "+string.Join(",",r.Id,r.Stamp,r.Plate,r.Detail,r.Amount)
                    +",ROW_NUMBER() OVER (ORDER BY "+r.Stamp+" DESC,"+r.Id+" DESC) AS seq"+source
                    +") AS records WHERE seq BETWEEN @first AND @last ORDER BY seq";
                Add(cmd,"@first",(page-1)*20+1);
                Add(cmd,"@last",page*20);
                using(var reader=cmd.ExecuteReader())
                while(reader.Read())
                {
                    r.Rows.Add(new Row{ Id=reader[0].ToString(),Stamp=string.Format("{0:yyyy-MM-dd HH:mm:ss}",reader[1]),
                        Plate=Mask(reader[2].ToString()),Detail=string.Format("{0:yyyy-MM-dd}",reader[3]).Trim(),
                        Amount=string.Format(CultureInfo.InvariantCulture,"{0:N2}",reader[4]) });
                }
                return r;
            }
        }
        static void Add(DbCommand cmd,string name,object value)
        {
            var p=cmd.CreateParameter(); p.ParameterName=name; p.Value=value; cmd.Parameters.Add(p);
        }
    }
}

