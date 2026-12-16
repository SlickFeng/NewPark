using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using NuonuoSDK;

namespace ParkPay
{
    internal interface IInvoiceTransport
    {
        string Token(string appKey,string secret);
        string Send(string url,string requestId,string appKey,string secret,string token,string taxId,string method,string json);
    }

    internal sealed class NuoNuoTransport : IInvoiceTransport
    {
        public string Token(string appKey,string secret)
        {
            return NNOpenSDK.getMerchantToken(appKey,secret);
        }
        public string Send(string url,string requestId,string appKey,string secret,string token,string taxId,string method,string json)
        {
            return NNOpenSDK.sendPostSyncRequest(url,requestId,appKey,secret,token,taxId,method,json);
        }
    }

    // One instance per seller. Only the server supplies configuration and billing data.
    internal sealed class InvoiceClient
    {
        readonly string url,key,secret,taxId;
        readonly IInvoiceTransport transport;

        internal InvoiceClient(IInvoiceTransport transport,string url,string key,string secret,string taxId)
        {
            Uri endpoint;
            if(transport==null || !Uri.TryCreate(url,UriKind.Absolute,out endpoint) ||
                endpoint.Scheme!=Uri.UriSchemeHttps || !string.IsNullOrEmpty(endpoint.UserInfo) ||
                string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(taxId))
                throw new ArgumentException("开票服务配置不完整");
            this.transport=transport;
            this.url=endpoint.AbsoluteUri;
            this.key=key;
            this.secret=secret;
            this.taxId=taxId;
        }

        internal string Query(string orderNo)
        {
            if(string.IsNullOrWhiteSpace(orderNo)) throw new ArgumentException("缺少订单号");
            return Send("nuonuo.ElectronInvoice.queryInvoiceResult",new {orderNos=new[]{orderNo}});
        }

        // Transport only. The caller must lock and verify a paid order before issuing.
        internal string Issue(object billingRequest)
        {
            if(billingRequest==null) throw new ArgumentNullException("billingRequest");
            return Send("nuonuo.OpeMplatform.requestBillingNew",billingRequest);
        }

        string Send(string method,object payload)
        {
            var json=new JavaScriptSerializer();
            var result=json.Deserialize<Dictionary<string,object>>(transport.Token(key,secret));
            object token;
            if(result==null || !result.TryGetValue("access_token",out token) || string.IsNullOrWhiteSpace(token as string))
                throw new InvalidOperationException("开票服务未返回有效令牌");
            return transport.Send(url,Guid.NewGuid().ToString("N"),key,secret,(string)token,taxId,method,json.Serialize(payload));
        }
    }
}
