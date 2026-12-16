# ParkPay 车场端

独立的 .NET Framework 4.5 MVC 工程，保留 Razor、月卡试算和诺诺 SDK。管理端位于同级 ParkPay.Admin.Web 与 ParkPay.Admin.Api，三者不共用发布目录。尚未接管真实支付、开票或现场二维码，不能替换生产网站。

## 按域名识别车场

LotDirectory 按请求域名查询运营库 PP_LotDomain 与 PP_Lot，仅匹配启用的域名和启用的车场。域名统一为小写，不含端口、协议和末尾点。未登记、停用或格式不对的域名返回 404，不回退到其他车场。命中结果缓存 1 分钟，未命中缓存 15 秒。运营库连接取自本工程目录 connectionStrings.config 中的 PARK_MANAGE_DB（缺省时读同名环境变量），只读、参数化查询。运营库固定为 SQL Server（云端 2008 R2），调试版与发布版一致。

调试版在 localhost 上可用 `?host=域名` 模拟扫码，页面按本场卡号缴费开关显示卡号入口。生产环境在真实支付渠道接入并验证前仍一律返回 404（含下单接口）。

## 缴费流程（本机预览）

按旧项目 PayController 还原：首页输入车牌或卡号查询，服务器在车场库按 LICENCE 或 ID_SN 找 M_CARD（DUTY=0）并分流——临停卡（ID_TYPE 0、3、7，IO 为 1 在场或 3 已付超时）按 M_FEE 计费；月卡（ID_TYPE 1 且 YUJIAOYUEFEI 大于零，本场开通月卡续费）选择 1 至 12 个月续费；储值卡、已过期月卡、不在场等给出明确提示。计费沿用旧程序集的 getFee（Services/LegacyFees，东雅轩/荔塘、汇美、协晟大厦三个版本），按运营库参数 billing/FeeEngine（dong、hui、xie）选择，未设置时用东雅轩版本。

- 查询 `POST /pay/query`：只读车场库，返回入场时间、停车时长、优惠、收费说明和金额。
- 支付方式按扫码环境：微信内只显示并只允许微信支付，支付宝内只显示并只允许支付宝支付（服务器按 UA 确定，不采用页面传来的选择）；普通浏览器两者都显示，由用户选择。只列出本场已配置收款商户的方式，都没有时提示到岗亭缴费。本机预览可加 `&scan=wechat` 或 `&scan=alipay` 模拟在微信、支付宝中扫码。注意：普通浏览器无法使用微信 JSAPI 支付，接入真实渠道时须为普通浏览器改用 H5 或扫码支付，或提示用微信、支付宝扫码。
- 下单 `POST /pay/order`：服务器重新计算金额，与页面确认的金额不同时不下单，返回新金额请用户确认。先写运营库 PP_PayOrder（待支付、待入账），再写车场库 M_Order（订单号 CZ+时间+随机数，IsSet=-10），与旧系统一致。
- 付款确认 `Orders.Confirm`：在运营库事务内记 PP_Callback、PP_Payment，订单改为已支付；重复通知不重复记账。
- 车场入账 `Orders.Post`：按旧过程 Proc_Order_ChePai、Order_Chong 用参数化 SQL 事务重写——M_Order 改为 IsSet=10；临停卡 M_CARD 改 IO=3、LASTDATE=计费时间、FREEMONEY/FREETIME 清零，写 BB_YiDongZhiFu（时租卡，s_BeiZhu=订单号）；月卡 ENDDATE 顺延并写月卡流水。已存在相同订单号的流水不重复写。入账失败记 PostingStatus=failed，已付款不报错给用户，再次调用可重试。
- 结果 `GET /pay/status`：页面轮询到入账完成；刷新页面可继续查看上一笔订单结果。
- 模拟支付 `POST /pay/simulate`：仅调试版 localhost 可用，代替渠道回调，不连接任何支付渠道。只允许对测试车场库（winplus20）使用。

页面每个请求都有加载状态（按钮转圈、支付确认遮罩）并防重复点击，网络超时 20 秒给出提示。车场库连接与管理 API 相同：PP_Lot.ConnectionCipher（本机 DPAPI）或本站 connectionStrings.config 的 PARK_DB_ 加车场编码。DPAPI 密文只能由保存它的 Windows 账号解开，生产中两个站点应用池账号不同时须改用服务器变量。

尚未完成：真实渠道下单与回调验签、退款、诺诺开票（成功页仅显示入口说明）、储值卡充值。临停缴费与月卡续费已在 winplus20 实测（测试库月费卡为卡号 3、23）。

## 车牌输入与开票配置

车牌不允许手动输入：页面显示 7 个方框（新能源 8 个），点击方框弹出专用键盘。第 1 位为省份，第 2 位仅字母，其后为字母和数字（不含 I、O），普通车牌最后一位另有学、警、港、澳、挂。广州车场默认“粤A”，可修改。最近使用的 3 个车牌只保存在本机浏览器，不上传。卡号使用数字键盘，只接受数字。

开票配置由运营端“开票企业”维护（PP_InvoiceProfile），诺诺参数在开票企业的“参数”中填写（PP_LotParam，脚本 006）。缴费端按车场读取是否启用及销方名称；密钥只在服务器解密，不下发到页面。

收款商户由运营端“支付路由 → 商户 → 参数”配置。Services/PaySettings.cs 按车场和支付方式（wechat/alipay）读取已启用商户及参数，密钥用 PARK_SECRET_KEY 解密（与管理 API 相同，写在本站 connectionStrings.config）。本机预览页脚显示两种支付方式的收款配置读取结果，只显示渠道和参数个数。真实渠道下单、回调验签和退款尚未接入。静态资源链接带文件修改时间版本号，避免微信内置浏览器缓存旧脚本。

## 发布

在 VS2017 中切换到 Release，右键项目“发布”到文件夹（全新目录），输出包含 Global.asax、Web.config、connectionStrings.config、Views、Content 和 bin。不得混入旧调试产物。
## 旧版兼容待核对
四个渠道为东雅轩微信官方、汇美直付、荔塘农商行、协晟大厦农行。保留原二级域名及二维码路径，逐个核对回调。东雅轩保留离场后凭二维码开票。旧程序集包含 M_Card、M_FEE、M_Order、CarParking、WxConfig 等引用，所属库和可用字段待确认。旧代码中出现的 Proc_Order_ChePai、Order_Chong、Order_ChongZhi 等名称仅作业务核查线索。新系统使用 C# 和参数化 SQL 事务重写，不调用旧过程。

## 业务对照和离线测试

在解决方案根目录用 PowerShell 7 执行以下命令（提取工具依赖 PowerShell 7 与 Visual Studio 2022）。旧部署默认读取解决方案上级目录的 旧部署，可用 -LegacyRoot 或 PARK_LEGACY_ROOT 指定。诺诺 SDK 统一引用解决方案的 lib/NuonuoSDK.dll。提取工具使用本机 Visual Studio 2022 Enterprise 自带的 ICSharpCode.Decompiler，仅处理四套 HaiTunDuoDuo.Controllers 和 Entity。输出位于 tests/ParkPay.FeeChecks/obj/Reference，不编入网站。测试替换了计费方法里的系统时间，以便复现样例。

```powershell
./tests/ParkPay.FeeChecks/ExtractFees.ps1
& "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2017\Enterprise\MSBuild\15.0\Bin\MSBuild.exe" ./tests/ParkPay.FeeChecks/FeeChecks.csproj
./tests/ParkPay.FeeChecks/bin/Debug/FeeChecks.exe
```

- 临停按 M_Card.ID_FEE 关联 M_FEE.ID_SN。费率类型 0、1、2 分别对应时段、时区、区段。旧代码在 IO=3 时改用 LASTDATE 并读取 Tfangxing。东雅轩与荔塘的三个费率方法相同。汇美与协晟的区段方法存在源码差异，实际金额差异待真实费率验证。
- 测试条件为免费 15 分钟、每小时 5 元、首段 24 小时。分别验证 15 分钟免费和 61 分钟 10 元，仅代表该样例。
- 月卡为 chong，ID_TYPE=1、DUTY=0、YUJIAOYUEFEI 大于零。页面展示 ENDDATE 加 1 至 12 个月，金额为月费乘月份。MonthlyQuote 只预览，不决定过期卡实际续期起点。储值充值为 chongzhi，旧版东雅轩页面要求 ID_TYPE=5 且未过期。
- 旧代码以 M_Order.IsSet=10 判断已处理。不能依赖浏览器回传的金额、订单状态和月份自动入账。旧过程内部写表顺序、并发控制和岗亭放行依据尚未核实。
- FeeChecks 同时核对按域名识别车场的规范化、不回退和缓存行为。Services/Invoices.cs 直接调用东雅轩 SDK 的 getMerchantToken 和 sendPostSyncRequest。测试替身仅核对开票和结果查询的调用参数。没有对外开放接口。正式接入前需按场验证卖方配置、订单归属、已付金额、重复申请和失败重查。

