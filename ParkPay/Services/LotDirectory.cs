using System;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace ParkPay
{
    // Parking lot info visible on the payment site. Contains no connection, merchant, or credential data.
    public sealed class LotSite
    {
        public string LotCode, DisplayName, City, ServicePhone;
        public int? GraceMinutes;
        public bool DirectEnabled, AdsEnabled, CardEnabled, MonthlyEnabled;
        // 电子发票：取自运营端“开票企业”（PP_InvoiceProfile）。凭据只保存变量名，不在此处读取。
        public bool InvoiceEnabled;
        public string SellerName;
    }

    public interface ILotSource
    {
        // Returns only lots where both the domain and the lot are enabled; null if not found.
        LotSite FindByHost(string host);
    }

    // Identify the parking lot by the domain in the request. Unknown domain → null, never falls back to another lot.
    public sealed class LotDirectory
    {
        static readonly Regex HostPattern=new Regex(@"\A[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?(?:\.[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?)+\z");
        sealed class Entry { public LotSite Site; public DateTime Expires; }

        readonly ILotSource source;
        readonly Func<DateTime> clock;
        readonly TimeSpan hit, miss;
        readonly ConcurrentDictionary<string,Entry> cache=new ConcurrentDictionary<string,Entry>();

        public LotDirectory(ILotSource source,Func<DateTime> clock,TimeSpan hit,TimeSpan miss)
        {
            if(source==null)throw new ArgumentNullException("source");
            this.source=source;
            this.clock=clock??(()=>DateTime.UtcNow);
            this.hit=hit; this.miss=miss;
        }

        // Matches the admin API's stored format: lowercase, no protocol, path, port, or trailing dot.
        public static string Normalize(string host)
        {
            if(string.IsNullOrWhiteSpace(host))return null;
            var value=host.Trim().TrimEnd('.').ToLowerInvariant();
            return value.Length<=253 && HostPattern.IsMatch(value)?value:null;
        }

        public LotSite Resolve(string host)
        {
            var key=Normalize(host);
            if(key==null)return null;
            var now=clock();
            Entry entry;
            if(cache.TryGetValue(key,out entry) && entry.Expires>now)return entry.Site;
            var site=source.FindByHost(key);
            // Cache misses only briefly too, so newly bound domains take effect quickly; cap size to block random-host floods.
            if(cache.Count>=1024)cache.Clear();
            cache[key]=new Entry{Site=site,Expires=now+(site==null?miss:hit)};
            return site;
        }
    }
}
