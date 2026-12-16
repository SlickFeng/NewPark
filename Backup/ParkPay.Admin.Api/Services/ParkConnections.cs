using System;
using System.Configuration;

namespace ParkPay.Management
{
    // 连接串读取顺序：站点 Web.config 的 connectionStrings（实际内容在同目录 connectionStrings.config），其次同名环境变量。
    // 名称：运营库 PARK_MANAGE_DB；车场库为 PP_Lot.DatabaseRef，即 PARK_DB_ 加车场编码。
    static class ParkConnections
    {
        public static string Get(string name)
        {
            var entry=ConfigurationManager.ConnectionStrings[name];
            if(entry!=null && !string.IsNullOrWhiteSpace(entry.ConnectionString)) return entry.ConnectionString;
            return Environment.GetEnvironmentVariable(name);
        }
    }
}
