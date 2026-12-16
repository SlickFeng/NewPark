# ParkPay 车场端

独立的 .NET Framework 4.5 MVC 工程，保留 Razor、月卡试算和诺诺 SDK。管理端位于同级 ParkPay.Admin.Web 与 ParkPay.Admin.Api，三者不共用发布目录。尚未接管真实支付、开票或现场二维码，不能替换生产网站。

## 按域名识别车场

LotDirectory 按请求域名查询运营库 PP_LotDomain 与 PP_Lot，仅匹配启用的域名和启用的车场。域名统一为小写，不含端口、协议和末尾点。未登记、停用或格式不对的域名返回 404，不回退到其他车场。命中结果缓存 1 分钟，未命中缓存 15 秒。运营库连接取自 Site/connectionStrings.config 中的 PARK_MANAGE_DB（缺省时读同名环境变量），只读、参数化查询。运营库固定为 SQL Server（云端 2008 R2），调试版与发布版一致。

调试版在 localhost 上可用 `?host=域名` 模拟扫码，页面按本场卡号缴费、月卡续费开关显示入口。生产环境在支付流程完成前仍一律返回 404。

## 发布

执行 dotnet build ParkPay.csproj -c Release。发布时使用全新目录，复制 Site 里的 Global.asax、Web.config、connectionStrings.config、Views 和静态资源，将 bin/Release 中的文件放入发布目录的 bin。不得混入旧调试产物。
## 旧版兼容待核对
四个渠道为东雅轩微信官方、汇美直付、荔塘农商行、协晟大厦农行。保留原二级域名及二维码路径，逐个核对回调。东雅轩保留离场后凭二维码开票。旧程序集包含 M_Card、M_FEE、M_Order、CarParking、WxConfig 等引用，所属库和可用字段待确认。旧代码中出现的 Proc_Order_ChePai、Order_Chong、Order_ChongZhi 等名称仅作业务核查线索。新系统使用 C# 和参数化 SQL 事务重写，不调用旧过程。

## 业务对照和离线测试

在解决方案根目录用 PowerShell 7 执行以下命令（提取工具依赖 PowerShell 7 与 Visual Studio 2022）。旧部署默认读取解决方案上级目录的 旧部署，可用 -LegacyRoot 或 PARK_LEGACY_ROOT 指定。诺诺 SDK 统一引用解决方案的 lib/NuonuoSDK.dll。提取工具使用本机 Visual Studio 2022 Enterprise 自带的 ICSharpCode.Decompiler，仅处理四套 HaiTunDuoDuo.Controllers 和 Entity。输出位于 tests/ParkPay.FeeChecks/obj/Reference，不编入网站。测试替换了计费方法里的系统时间，以便复现样例。

```powershell
./tests/ParkPay.FeeChecks/ExtractFees.ps1
dotnet build ./tests/ParkPay.FeeChecks/FeeChecks.csproj
./tests/ParkPay.FeeChecks/bin/Debug/net45/FeeChecks.exe
```

- 临停按 M_Card.ID_FEE 关联 M_FEE.ID_SN。费率类型 0、1、2 分别对应时段、时区、区段。旧代码在 IO=3 时改用 LASTDATE 并读取 Tfangxing。东雅轩与荔塘的三个费率方法相同。汇美与协晟的区段方法存在源码差异，实际金额差异待真实费率验证。
- 测试条件为免费 15 分钟、每小时 5 元、首段 24 小时。分别验证 15 分钟免费和 61 分钟 10 元，仅代表该样例。
- 月卡为 chong，ID_TYPE=1、DUTY=0、YUJIAOYUEFEI 大于零。页面展示 ENDDATE 加 1 至 12 个月，金额为月费乘月份。MonthlyQuote 只预览，不决定过期卡实际续期起点。储值充值为 chongzhi，旧版东雅轩页面要求 ID_TYPE=5 且未过期。
- 旧代码以 M_Order.IsSet=10 判断已处理。不能依赖浏览器回传的金额、订单状态和月份自动入账。旧过程内部写表顺序、并发控制和岗亭放行依据尚未核实。
- FeeChecks 同时核对按域名识别车场的规范化、不回退和缓存行为。Services/Invoices.cs 直接调用东雅轩 SDK 的 getMerchantToken 和 sendPostSyncRequest。测试替身仅核对开票和结果查询的调用参数。没有对外开放接口。正式接入前需按场验证卖方配置、订单归属、已付金额、重复申请和失败重查。

