using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.Globalization;
using System.Diagnostics;
using System.Linq;
using System.Web.Mvc;

namespace ParkPay.Management
{
    // 旧记录增量同步：从车场库只读复制到运营库（脚本 005、008）。
    // 旧系统流程（反编译四套旧部署核对）：缴费页下单写 M_Order（IsSet=-10），支付回调后存储过程把 IsSet 改为 10，
    // 并写支付流水 BB_YiDongZhiFu（s_BeiZhu=订单号，s_ShuoMing=渠道交易号）；开票成功写 bb_dianziliushui（beizhu1=订单号）。
    // 流水按原表自增编号推进进度；每次回看最近 200 个编号，补上晚提交的记录；主键（车场+类型+编号）保证不重复。
    // 订单表没有自增编号且状态会变，每次全量比对，按 OrderGuid 新增或更新。
    public sealed partial class AdminController
    {
        sealed class LegacySource
        {
            public string Kind, Table, Id, Select;
        }
        // 字段名固定，不接受外部输入。金额为 float，按两位小数转换。
        static readonly LegacySource[] LegacySources={
            new LegacySource{Kind="pay",Table="BB_YiDongZhiFu",Id="ID",Select=
                "ID,COALESCE(t_JieSuanShiJian,caozuoshijian),s_ChePai,f_JinE,f_YouHuiJinE,s_ShouFeiFangShi,NULL,t_KaiShiShiJian,NULL,NULL,NULL,NULL,s_ShuoMing,s_BeiZhu"},
            new LegacySource{Kind="card",Table="DATA_LONGFEE",Id="ID_SN",Select=
                "ID_SN,OCCUR_DATE,LICENCE,FEE,NULL,NULL,ID_CARD,BEGIN_DATE,CLOSE_DATE,NULL,NULL,NULL,NOTES,NULL"},
            new LegacySource{Kind="invoice",Table="bb_dianziliushui",Id="Idsn",Select=
                "Idsn,shijian,cphao,jine,NULL,spmc,NULL,NULL,NULL,fphao,gfmc,gfsh,beizhu2,beizhu1"}
        };
        static readonly string[] LegacyColumns={"SourceId","OccurredAt","Plate","Amount","Discount","Method","CardNo","StartAt","EndAt","InvoiceNo","BuyerName","BuyerTaxNo","Note","OrderNo"};
        static readonly int[] LegacyLimits={0,0,64,0,0,40,32,0,0,40,100,40,80,64};
        const int LegacyBatch=1000, LegacyLookback=200;
        static readonly ConcurrentDictionary<string,bool> Syncing=new ConcurrentDictionary<string,bool>();

        static bool MissingTable(DbException e){
            var sql=e as SqlException;
            return sql!=null && (sql.Number==208||sql.Number==207); // 缺表或缺列：有待执行的脚本
        }

        static bool OrdersReady(Store db){
            return db.Scalar("SELECT CASE WHEN OBJECT_ID('dbo.PP_LegacyOrder','U') IS NULL OR COL_LENGTH('dbo.PP_LegacyRecord','OrderNo') IS NULL THEN 0 ELSE 1 END").Equals(1);
        }

        // 停车场详情中的同步进度；脚本 005 未执行时返回 null；008 未执行时不含支付订单一行。
        static object LegacyStatus(Store db,string lot){
            try{
                bool orders=OrdersReady(db);
                var rows=db.Rows(@"SELECT k.Kind,s.LastSourceId,s.LastSyncAt,s.LastAdded,s.LastError,
                    CASE WHEN k.Kind='order' THEN "+(orders?"(SELECT COUNT(*) FROM PP_LegacyOrder o WHERE o.LotCode=@v0)":"0")+@"
                    ELSE (SELECT COUNT(*) FROM PP_LegacyRecord r WHERE r.LotCode=@v0 AND r.Kind=k.Kind) END AS Total
                    FROM ("+(orders?"SELECT 'order' AS Kind UNION ALL SELECT 'pay'":"SELECT 'pay' AS Kind")+@" UNION ALL SELECT 'card' UNION ALL SELECT 'invoice') k
                    LEFT JOIN PP_LegacySync s ON s.LotCode=@v0 AND s.Kind=k.Kind",lot);
                return rows;
            }catch(DbException e){ if(MissingTable(e))return null; throw; }
        }

        ActionResult SyncLegacy(DbConnection manage,Store store,string user)
        {
            var lot=(Request.Form["LotCode"]??"").Trim();
            var row=store.Rows("SELECT l.DatabaseType,l.ConnectionCipher FROM PP_Lot l WHERE l.LotCode=@v1 AND l.Enabled=1 AND l.LotCode IN ("+Scope("@v0")+")",user,lot).SingleOrDefault();
            if(row==null)return Fail(404,"停车场不存在、已停用或无权限");
            if(LegacyStatus(store,lot)==null)return Fail(409,"请先执行数据库脚本 005-legacy-sync.sql");
            if(!OrdersReady(store))return Fail(409,"请先执行数据库脚本 008-legacy-orders.sql");
            bool full=Request.Form["Full"]=="1";
            if(!Syncing.TryAdd(lot,true))return Fail(409,"该停车场正在同步，请稍后刷新");
            try{
                var clock=Stopwatch.StartNew();
                var startedAt=DateTime.Now;
                var log=new List<object[]>();
                var results=new List<object>();
                var summary=new List<string>();
                using(var source=LotConnection((string)row["DatabaseType"],SavedConnection(lot,row["ConnectionCipher"] as string))){
                    source.Open();
                    bool mysql=(string)row["DatabaseType"]=="mysql";
                    {
                        int added=0,updated=0,scanned=0; string error=null;
                        try{ SyncOrders(source,manage,lot,out scanned,out added,out updated); }
                        catch(DbException e){ error=e is SqlException||e.GetType().Name.StartsWith("MySql")?"读取车场表失败：请检查表 M_Order 是否存在及账号权限":"同步失败"; }
                        catch(InvalidCastException){ error="字段格式与预期不符：请核对表 M_Order"; }
                        catch(FormatException){ error="字段格式与预期不符：请核对表 M_Order"; }
                        RecordProgress(store,lot,"order",scanned,added+updated,error);
                        results.Add(new {kind="order",added,updated,scanned,lastId=scanned,more=false,error});
                        log.Add(new object[]{"order",scanned,added,updated,null,error});
                        summary.Add("order+"+added+"~"+updated+(error==null?"":"!"));
                    }
                    foreach(var spec in LegacySources){
                        int added=0,scanned=0; bool more=false; string error=null;
                        long last=Convert.ToInt64(store.Scalar("SELECT LastSourceId FROM PP_LegacySync WHERE LotCode=@v0 AND Kind=@v1",lot,spec.Kind)??0L);
                        // Full=1：从头核对一遍，补写已同步记录缺少的订单号（不会重复新增）。
                        long from=full?0:Math.Max(0,last-LegacyLookback);
                        try{
                            while(true){
                                var batch=ReadLegacy(source,spec,from,mysql);
                                if(batch.Count==0)break;
                                scanned+=batch.Count;
                                added+=SaveLegacy(manage,lot,spec.Kind,batch);
                                from=Convert.ToInt64(batch[batch.Count-1][0]);
                                last=Math.Max(last,from);
                                // 单次请求最多约 40 秒，余下的再点一次同步继续。
                                if(batch.Count<LegacyBatch)break;
                                if(clock.Elapsed.TotalSeconds>40){more=true;break;}
                            }
                        }catch(DbException e){ error=e is SqlException||e.GetType().Name.StartsWith("MySql")?"读取车场表失败：请检查表 "+spec.Table+" 是否存在及账号权限":"同步失败"; }
                        catch(InvalidCastException){ error="字段格式与预期不符：请核对表 "+spec.Table; }
                        catch(FormatException){ error="字段格式与预期不符：请核对表 "+spec.Table; }
                        RecordProgress(store,lot,spec.Kind,last,added,error);
                        results.Add(new {kind=spec.Kind,added,scanned,lastId=last,more,error});
                        log.Add(new object[]{spec.Kind,scanned,added,0,last,error});
                        summary.Add(spec.Kind+"+"+added+(error==null?"":"!"));
                    }
                }
                WriteSyncLog(store,lot,user,full,startedAt,log);
                store.Exec("INSERT INTO PP_Audit(EventId,AccountName,LotCode,ActionCode,TargetRef) VALUES (@v0,@v1,@v2,@v3,@v4)",
                    Guid.NewGuid().ToString("N"),user,lot,"legacy.sync",
                    string.Join(" ",summary));
                return Json(new {results});
            }finally{ bool ignored; Syncing.TryRemove(lot,out ignored); }
        }

        static List<object[]> ReadLegacy(DbConnection source,LegacySource spec,long after,bool mysql)
        {
            using(var cmd=source.CreateCommand()){
                cmd.CommandTimeout=30;
                cmd.CommandText=(mysql?"SELECT ":"SELECT TOP "+LegacyBatch+" ")+spec.Select+" FROM "+spec.Table+" WHERE "+spec.Id+">@after ORDER BY "+spec.Id+(mysql?" LIMIT "+LegacyBatch:"");
                var p=cmd.CreateParameter();p.ParameterName="@after";p.Value=after;cmd.Parameters.Add(p);
                var rows=new List<object[]>();
                using(var r=cmd.ExecuteReader())
                while(r.Read()){
                    var values=new object[LegacyColumns.Length];
                    for(int i=0;i<values.Length;i++){
                        object v=r.IsDBNull(i)?null:r.GetValue(i);
                        if(v is string){
                            var text=((string)v).Trim();
                            v=text.Length==0?null:LegacyLimits[i]>0&&text.Length>LegacyLimits[i]?text.Substring(0,LegacyLimits[i]):text;
                        }
                        if(i==0)v=Convert.ToInt64(v);
                        if((i==3||i==4)&&v!=null)v=Math.Round(Convert.ToDecimal(v),2);
                        if(i==6&&v!=null)v=Convert.ToString(v);
                        values[i]=v;
                    }
                    if(values[3]==null)values[3]=0m;
                    rows.Add(values);
                }
                return rows;
            }
        }

        // 订单：M_Order 字段多为文本（时间按服务器区域格式保存），逐条解析；不复制微信 OpenId 等个人标识。
        const string OrderSelect="SELECT OrderGuid,OrderNo,Type,ChePaiHao,CardNo,PayMoney,f_YouHuiJinE,t_YouHuiShiJian,YueFen,InnerTime,OutTime,CreateTime,IsSet FROM M_Order";
        static readonly CultureInfo[] TimeCultures={CultureInfo.GetCultureInfo("zh-CN"),CultureInfo.InvariantCulture};
        static object LegacyTime(object v){
            if(v==null||v is DBNull)return null;
            if(v is DateTime)return v;
            DateTime t;
            foreach(var c in TimeCultures)
                if(DateTime.TryParse(Convert.ToString(v).Trim(),c,DateTimeStyles.None,out t)&&t.Year>=1753)return t;
            return null;
        }
        static string Cut(object v,int max){
            if(v==null||v is DBNull)return null;
            var text=Convert.ToString(v).Trim();
            return text.Length==0?null:text.Length>max?text.Substring(0,max):text;
        }
        static object Money(object v){
            if(v==null||v is DBNull)return null;
            var text=Convert.ToString(v,CultureInfo.InvariantCulture).Trim();
            if(text.Length==0)return null;
            return Math.Round(Convert.ToDecimal(text,CultureInfo.InvariantCulture),2);
        }

        static void SyncOrders(DbConnection source,DbConnection manage,string lot,out int scanned,out int added,out int updated)
        {
            scanned=added=updated=0;
            // 运营库已有订单：OrderGuid → 订单号|状态|金额，未变化的不重写。
            var known=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            var store=new Store(manage,null);
            foreach(var r in store.Rows("SELECT OrderGuid,OrderNo,LegacyStatus,Amount FROM PP_LegacyOrder WHERE LotCode=@v0",lot))
                known[(string)r["OrderGuid"]]=r["OrderNo"]+"|"+r["LegacyStatus"]+"|"+Convert.ToDecimal(r["Amount"]).ToString("0.00",CultureInfo.InvariantCulture);
            var rows=new List<object[]>();
            using(var cmd=source.CreateCommand()){
                cmd.CommandTimeout=60;
                cmd.CommandText=OrderSelect;
                using(var r=cmd.ExecuteReader())
                while(r.Read()){
                    scanned++;
                    var guid=Cut(r.GetValue(0),64); var no=Cut(r.GetValue(1),64);
                    if(guid==null||no==null)continue;
                    object status=r.IsDBNull(12)?null:(object)Convert.ToInt32(r.GetValue(12));
                    object months=r.IsDBNull(8)?null:(object)Convert.ToInt32(r.GetValue(8));
                    var amount=Money(r.GetValue(5))??0m;
                    rows.Add(new object[]{lot,guid,no,Cut(r.GetValue(2),16),Cut(r.GetValue(3),64),Cut(r.GetValue(4),50),amount,
                        Money(r.GetValue(6)),Money(r.GetValue(7)),months,LegacyTime(r.GetValue(9)),LegacyTime(r.GetValue(10)),LegacyTime(r.GetValue(11)),status});
                }
            }
            for(int i=0;i<rows.Count;i+=LegacyBatch){
                using(var tx=manage.BeginTransaction(IsolationLevel.ReadCommitted)){
                    var db=new Store(manage,tx);
                    foreach(var v in rows.Skip(i).Take(LegacyBatch)){
                        string old;
                        string now=v[2]+"|"+v[13]+"|"+((decimal)v[6]).ToString("0.00",CultureInfo.InvariantCulture);
                        if(!known.TryGetValue((string)v[1],out old)){
                            added+=db.Exec(@"INSERT INTO PP_LegacyOrder(LotCode,OrderGuid,OrderNo,OrderType,Plate,CardNo,Amount,Discount,DiscountMinutes,Months,EnteredAt,ChargedAt,CreatedAt,LegacyStatus)
                                SELECT @v0,@v1,@v2,@v3,@v4,@v5,@v6,@v7,@v8,@v9,@v10,@v11,@v12,@v13
                                WHERE NOT EXISTS (SELECT 1 FROM PP_LegacyOrder WITH (UPDLOCK,HOLDLOCK) WHERE LotCode=@v0 AND OrderGuid=@v1)",v);
                        }else if(old!=now){
                            updated+=db.Exec(@"UPDATE PP_LegacyOrder SET OrderNo=@v2,OrderType=@v3,Plate=@v4,CardNo=@v5,Amount=@v6,Discount=@v7,DiscountMinutes=@v8,Months=@v9,
                                EnteredAt=@v10,ChargedAt=@v11,CreatedAt=@v12,LegacyStatus=@v13,UpdatedAt=GETDATE() WHERE LotCode=@v0 AND OrderGuid=@v1",v);
                        }
                        known[(string)v[1]]=now;
                    }
                    tx.Commit();
                }
            }
        }

        // 一批一个事务；已存在的编号跳过（仅补写此前未同步的订单号）。返回新增条数。
        static int SaveLegacy(DbConnection manage,string lot,string kind,List<object[]> batch)
        {
            int added=0;
            using(var tx=manage.BeginTransaction(IsolationLevel.ReadCommitted)){
                var store=new Store(manage,tx);
                var args=new object[LegacyColumns.Length+2];
                string sql="INSERT INTO PP_LegacyRecord(LotCode,Kind,"+string.Join(",",LegacyColumns)+") SELECT @v0,@v1,"
                    +string.Join(",",LegacyColumns.Select((c,i)=>"@v"+(i+2)))
                    +" WHERE NOT EXISTS (SELECT 1 FROM PP_LegacyRecord WITH (UPDLOCK,HOLDLOCK) WHERE LotCode=@v0 AND Kind=@v1 AND SourceId=@v2)";
                string fill="UPDATE PP_LegacyRecord SET OrderNo=@v"+(LegacyColumns.Length+1)+" WHERE LotCode=@v0 AND Kind=@v1 AND SourceId=@v2 AND OrderNo IS NULL";
                foreach(var row in batch){
                    args[0]=lot;args[1]=kind;
                    Array.Copy(row,0,args,2,row.Length);
                    int n=store.Exec(sql,args);
                    added+=n;
                    if(n==0&&row[row.Length-1]!=null)store.Exec(fill,args);
                }
                tx.Commit();
            }
            return added;
        }

        // 同步日志（脚本 009）：每类一行，只记时间、条数和错误，不含同步内容。未执行 009 时跳过。
        static void WriteSyncLog(Store store,string lot,string user,bool full,DateTime startedAt,List<object[]> log)
        {
            var run=Guid.NewGuid().ToString("N");
            try{
                foreach(var e in log)
                    store.Exec(@"INSERT INTO PP_LegacySyncLog(RunId,Kind,LotCode,AccountName,FullScan,StartedAt,FinishedAt,Scanned,Added,Updated,LastSourceId,LastError)
                        VALUES (@v0,@v1,@v2,@v3,@v4,@v5,GETDATE(),@v6,@v7,@v8,@v9,@v10)",run,e[0],lot,user,full?1:0,startedAt,e[1],e[2],e[3],e[4],e[5]);
            }catch(DbException ex){ if(!MissingTable(ex))throw; }
        }

        static void RecordProgress(Store store,string lot,string kind,long last,int added,string error)
        {
            if(store.Exec("UPDATE PP_LegacySync SET LastSourceId=@v2,LastSyncAt=GETDATE(),LastAdded=@v3,LastError=@v4 WHERE LotCode=@v0 AND Kind=@v1",lot,kind,last,added,error)==0)
                store.Exec("INSERT INTO PP_LegacySync(LotCode,Kind,LastSourceId,LastSyncAt,LastAdded,LastError) VALUES (@v0,@v1,@v2,GETDATE(),@v3,@v4)",lot,kind,last,added,error);
        }
    }
}
