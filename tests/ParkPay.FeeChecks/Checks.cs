using System;
using ParkPay;

class Checks
{
    sealed class FakeTransport : IInvoiceTransport
    {
        public string Token(string key,string secret) { return "{\"access_token\":\"test\"}"; }
        public string Send(string url,string requestId,string key,string secret,string token,string taxId,string method,string json)
        {
            Check(token=="test" && taxId=="seller" && requestId.Length==32);
            return method+" "+json;
        }
    }
    static void Check(bool ok)
    {
        if(!ok) throw new Exception("Unexpected fee result");
    }
    sealed class FakeLots : ILotSource
    {
        public int Calls;
        public LotSite FindByHost(string host)
        {
            Calls++;
            return host=="gz01.example.com"?new LotSite{LotCode="GZ01",DisplayName="测试",City="广州市",CardEnabled=true}:null;
        }
    }
    static void LotChecks()
    {
        Check(LotDirectory.Normalize(" GZ01.Example.COM. ")=="gz01.example.com");
        foreach(var bad in new[]{null,"","localhost","gz01.example.com:443","http://gz01.example.com","a/b.com","-a.com","a..com"})
            Check(LotDirectory.Normalize(bad)==null);
        var now=new DateTime(2026,1,1);
        var source=new FakeLots();
        var lots=new LotDirectory(source,()=>now,TimeSpan.FromMinutes(1),TimeSpan.FromSeconds(15));
        Check(lots.Resolve("GZ01.example.com").LotCode=="GZ01");
        Check(lots.Resolve("gz01.example.com").LotCode=="GZ01" && source.Calls==1);
        // Unknown domains never fall back to another lot
        Check(lots.Resolve("other.example.com")==null && lots.Resolve("example.com")==null);
        Check(lots.Resolve("gz01.example.com:80")==null);
        int calls=source.Calls;
        Check(lots.Resolve("other.example.com")==null && source.Calls==calls);
        now=now.AddSeconds(16);
        Check(lots.Resolve("other.example.com")==null && source.Calls==calls+1);
        now=now.AddMinutes(1);
        Check(lots.Resolve("gz01.example.com").LotCode=="GZ01" && source.Calls==calls+2);
        Console.WriteLine("Lot domain resolution OK");
    }
    // 商户密钥加密：能解开；换主密钥、挪到其他商户或参数、改动密文都应失败。
    static void SecretChecks()
    {
        var key=new byte[32]; new System.Random(7).NextBytes(key);
        var other=(byte[])key.Clone(); other[0]^=1;
        var plain=System.Text.Encoding.UTF8.GetBytes("签名密钥-abc");
        var context=ParkPay.Common.SecretBox.Context("GZ01","merchant:wx","ApiKey");
        var sealed1=ParkPay.Common.SecretBox.Seal(key,context,plain);
        Check(sealed1.StartsWith("v1:") && sealed1!=ParkPay.Common.SecretBox.Seal(key,context,plain));
        Check(System.Text.Encoding.UTF8.GetString(ParkPay.Common.SecretBox.Open(key,context,sealed1))=="签名密钥-abc");
        var body=System.Convert.FromBase64String(sealed1.Substring(3)); body[20]^=1;
        var bad=new[]{
            new System.Func<byte[]>(()=>ParkPay.Common.SecretBox.Open(other,context,sealed1)),
            ()=>ParkPay.Common.SecretBox.Open(key,ParkPay.Common.SecretBox.Context("GZ02","merchant:wx","ApiKey"),sealed1),
            ()=>ParkPay.Common.SecretBox.Open(key,ParkPay.Common.SecretBox.Context("GZ01","merchant:wx","AppSecret"),sealed1),
            ()=>ParkPay.Common.SecretBox.Open(key,context,"v1:"+System.Convert.ToBase64String(body)),
            ()=>ParkPay.Common.SecretBox.Open(key,context,"v1:abc"),
            ()=>ParkPay.Common.SecretBox.Open(key,context,"plain-text")};
        foreach(var open in bad){
            try{ open(); Check(false); }catch(System.Security.Cryptography.CryptographicException){}
        }
        Check(ParkPay.Common.SecretBox.ParseKey(" ")==null);
        foreach(var text in new[]{"not base64!","AAAA"}){
            try{ ParkPay.Common.SecretBox.ParseKey(text); Check(false); }catch(System.Security.Cryptography.CryptographicException){}
        }
        Console.WriteLine("Secret parameters OK");
    }
    static void Main()
    {
        LotChecks();
        SecretChecks();
        var client=new InvoiceClient(new FakeTransport(),"https://example.invalid/","key","secret","seller");
        Check(client.Query("A1")=="nuonuo.ElectronInvoice.queryInvoiceResult {\"orderNos\":[\"A1\"]}");
        Check(client.Issue(new {orderNo="A1"})=="nuonuo.OpeMplatform.requestBillingNew {\"orderNo\":\"A1\"}");
        Console.WriteLine("Invoice transport offline OK");
        var date=new DateTime(2024,1,31,23,59,59);
        var quote=MonthlyQuote.Preview(1,0,99.50m,date,1);
        Check(quote.Through==new DateTime(2024,2,29,23,59,59));
        Check(MonthlyQuote.Preview(1,0,99.50m,date,12).Amount==1194m);
        foreach(int m in new[]{0,13})
        {
            try { MonthlyQuote.Preview(1,0,99m,date,m); Check(false); }
            catch(ArgumentOutOfRangeException){}
        }
        try { MonthlyQuote.Preview(5,0,99m,date,1); Check(false); }
        catch(InvalidOperationException){}
        Console.WriteLine("Monthly preview OK");
        {
            var card=new Dong.M_Card {DUTY="0",IO=1,ID_TYPE=0,INNTIME="2024-01-31 23:59:59",FREETIME="0"};
            var fee=new Dong.M_FEE {ID_TYPE=0,FREEINNTIME=15,TIMEDURA1=24,TIMEUNIT1=60,FEE_UNIT1=5,FEE_MAX_1=50};
            decimal discount,free;
            DateTime entry;
            var engine=new Dong.Fees();
            Check(engine.getFee(card,fee,date.AddMinutes(15),out discount,out free,out entry)==0);
            var price=engine.getFee(card,fee,date.AddMinutes(61),out discount,out free,out entry);
            Console.WriteLine("Dong: 61 min = "+price);
            Check(price==10m);
        }
        {
            var card=new Hui.M_Card {DUTY="0",IO=1,ID_TYPE=0,INNTIME="2024-01-31 23:59:59",FREETIME="0"};
            var fee=new Hui.M_FEE {ID_TYPE=0,FREEINNTIME=15,TIMEDURA1=24,TIMEUNIT1=60,FEE_UNIT1=5,FEE_MAX_1=50};
            decimal discount,free;
            DateTime entry;
            var engine=new Hui.Fees();
            Check(engine.getFee(card,fee,date.AddMinutes(15),out discount,out free,out entry)==0);
            var price=engine.getFee(card,fee,date.AddMinutes(61),out discount,out free,out entry);
            Console.WriteLine("Hui: 61 min = "+price);
            Check(price==10m);
        }
        {
            var card=new Li.M_Card {DUTY="0",IO=1,ID_TYPE=0,INNTIME="2024-01-31 23:59:59",FREETIME="0"};
            var fee=new Li.M_FEE {ID_TYPE=0,FREEINNTIME=15,TIMEDURA1=24,TIMEUNIT1=60,FEE_UNIT1=5,FEE_MAX_1=50};
            decimal discount,free;
            DateTime entry;
            var engine=new Li.Fees();
            Check(engine.getFee(card,fee,date.AddMinutes(15),out discount,out free,out entry)==0);
            var price=engine.getFee(card,fee,date.AddMinutes(61),out discount,out free,out entry);
            Console.WriteLine("Li: 61 min = "+price);
            Check(price==10m);
        }
        {
            var card=new Xie.M_Card {DUTY="0",IO=1,ID_TYPE=0,INNTIME="2024-01-31 23:59:59",FREETIME="0"};
            var fee=new Xie.M_FEE {ID_TYPE=0,FREEINNTIME=15,TIMEDURA1=24,TIMEUNIT1=60,FEE_UNIT1=5,FEE_MAX_1=50};
            decimal discount,free;
            DateTime entry;
            var engine=new Xie.Fees();
            Check(engine.getFee(card,fee,date.AddMinutes(15),out discount,out free,out entry)==0);
            var price=engine.getFee(card,fee,date.AddMinutes(61),out discount,out free,out entry);
            Console.WriteLine("Xie: 61 min = "+price);
            Check(price==10m);
        }
    }
}
