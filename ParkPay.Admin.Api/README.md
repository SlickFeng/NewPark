# ParkPay 管理 API

独立的 .NET Framework 4.5 工程，使用 MVC 5 的 JsonResult。GET /reports/pay、/reports/card、/reports/invoice 直接只读查询车场库（支持 lot、start、end、page），运营端界面已不再使用，保留作车场库读取检查。无 Razor 页面，依赖项不含车场工程和诺诺 SDK。

## 运营管理
GET /ops/session 返回身份和已授权的停车场。GET /ops/{module} 读取管理库，按 lot、q、page、日期及对应状态过滤。关键词 q 最长 100 字符，%、_、[ 按字面匹配。配置更新通过 POST 表单提交，需附 X-ParkPay 取值 manage，op 取 create、update，routes 支持 remove。操作权限和写入字段在服务端校验，写入与操作日志使用同一事务。财务流水和日志只读。

运营人员可维护已授权的停车场、域名、渠道、商户、路由、开票企业、广告位、日报及负责人。负责人只读已授权且启用的停车场业务。首个平台运营账号由部署方预置。开户时必须选定一个停车场，编辑不能换场。旧 grants 页面仅读取绑定。

tests/ParkPay.Admin.Api/Operations.ps1 依赖本机 MySQL 并自行建库，已停用，仅供参考。

## 开发
在 VS2017 中生成本项目。运营库固定为 SQL Server，调试版只接受 localhost 的 HTTP 请求，发布版要求 HTTPS。在本工程目录的 connectionStrings.config 填好云端连接后，运行解决方案根目录的 ./tests/ParkPay.Admin.Api/Smoke.ps1。联调见同级 ParkPay.Admin.Web 的 README。

## 发布
在 VS2017 中切换到 Release，右键项目“发布”到全新文件夹，输出包含 Global.asax、Web.config、connectionStrings.config 和 bin，整体作为新 IIS 应用根目录。仅部署 Release，使用 SQL Server。与车场独立建立应用池。管理前端所在 IIS 站点下将 /api 设置为指向本工程发布目录的独立应用。将 AdminHost 设为管理域名，不含端口。启用 HTTPS，IIS 使用匿名访问让应用处理登录。登录使用 POST /auth/login，退出使用 POST /auth/logout，均需要 X-ParkPay 请求头。会话保留 8 小时，应用池重启需重新登录。

connectionStrings.config 中 PARK_MANAGE_DB 指向 parkmanage；车场未在运营端录入加密连接时读取 PARK_DB_ 加车场编码的条目，配置中没有再读同名环境变量。数据库脚本统一在解决方案根目录 Database/，新建运营库使用 Database/SqlServer/001-schema.sql，迁移步骤见 Database/SqlServer/README.md。operator 用 PP_LotGrant 授权，manager 只看 PP_Account.LotCode 对应的启用车场。连接使用 Windows DPAPI CurrentUser 加密，启用 IIS 应用池加载用户配置文件，切换服务身份或服务器需重新录入。未录入的老场继续读取 PARK_DB_ 加编码。连接信息仅由 API 应用池读取，不在前端设置。生产 SQL Server 2008 R2 尚未联调。

## 旧记录同步

旧系统（反编译四套旧部署及 winplus20 存储过程核对）的写入流程：缴费页下单时写 M_Order（订单号 CZ+时间+随机数，IsSet=-10），支付回调验证后调用存储过程 Proc_Order_ChePai（临停）、Order_Chong（月卡续费）、Order_ChongZhi（储值充值）或 Order_Zhifu（上海富友版本），把 IsSet 改为 10，并写支付流水 BB_YiDongZhiFu（s_BeiZhu=订单号，s_ShuoMing=渠道交易号）；开票成功后写发票流水 bb_dianziliushui（beizhu1=订单号）。农商行版本支付后会把 M_Order.OrderNo 改为银行订单号，因此订单以 OrderGuid 为键。

脚本 008-legacy-orders.sql 新建 PP_LegacyOrder，并给 PP_LegacyRecord 增加 OrderNo。同步时订单表每次全量读取（不含微信 OpenId 等个人标识），按 OrderGuid 新增，订单号、状态或金额变化时更新；支付流水、发票流水同时写入订单号。“全部重新核对”（Full=1）从头扫描流水，只补写此前缺少的订单号，不重复新增。运营端页面按业务合并：支付订单（/orders）＝ PP_PayOrder ＋ PP_LegacyOrder，支付流水（/payments）＝ PP_Payment ＋ 同步的 BB_YiDongZhiFu，发票流水（/invoices）＝ PP_Invoice ＋ 同步的 bb_dianziliushui，长期卡收费（/cards）为同步的 DATA_LONGFEE。“来源”（Origin：platform 缴费端、legacy 旧系统同步）可筛选；同一订单号（发票为发票号）已有平台记录时不显示同步副本，供缴费端同时写车场库后避免重复。

脚本 009-legacy-sync-log.sql 新建 PP_LegacySyncLog：每次同步每类一行，记同步时间、操作人、读取／新增／更新条数、同步到的原编号和错误，不含同步内容。“已同步旧记录”（/legacy）显示本表；未执行 009 时同步照常，只是不记日志。

脚本 Database/SqlServer/005-legacy-sync.sql 新建 PP_LegacyRecord 与 PP_LegacySync。平台运营在停车场详情点击“立即同步”（POST /api/ops/sync），接口只读该车场库的 BB_YiDongZhiFu、DATA_LONGFEE、bb_dianziliushui，按原表自增编号增量复制，每次回看最近 200 个编号补漏，主键为车场+类型+原编号，重复同步不产生重复行。单次请求最多约 40 秒，未完成时提示再次同步；同一车场同时只允许一个同步。结果记入操作日志 legacy.sync。列表页按角色限定车场，车牌部分遮挡，可按完整车牌搜索和导出。

## 支付与开票参数

脚本 Database/SqlServer/006-lot-params.sql 新建 PP_LotParam，并把商户、开票企业的 CredentialRef 改为选填（运营端不再填写）。脚本 007 把渠道 zhifu 的显示名改为“上海富友”（编码不变）。

收款在“商户支付配置”（/merchants）一次配完，接口为 GET/POST /api/ops/payconfig：

1. 选择商户（停车场）。
2. 选择支付渠道。每场每个渠道一套配置，商户编码自动取渠道编码；同渠道已存在时提示改为编辑。
3. 按渠道填写商户号、终端号和渠道参数。参数名对照旧部署配置项：微信官方为 WebChatMchId、AppId、AppSecret、AppKey 及可选退款证书；上海富友为 mchntid、terminalid、miyao；农业银行为 mchntid、terminalid、miyao、sign、signkey、billName、epayCode、merchantId、rcvMerchantId；农商行为 MchId、Url、AppId、AppSecret、MchKey、card_accptr_id、card_accptr_termnl_id。
4. 勾选用于微信扫码和/或支付宝扫码。勾选即把本场该扫码方式改为使用此配置（替换原配置），取消勾选则撤销；微信官方只能用于微信；停用的配置不能勾选。
5. 启用或停用。

商户、参数、支付路由在同一事务内写入，并分别记入操作日志（merchants.create/update、params.update、routes.update）。“支付路由”页仍可查看和单独调整。开票企业的诺诺参数在开票企业 → “参数”填写（GET/POST /api/ops/params，Scope=invoice）：接口地址（https）、appKey、appSecret。

普通参数明文保存；密钥和证书用 AES-256 加密并以 HMAC-SHA256 校验，密文绑定“车场/范围/参数名”。平台运营打开详情或编辑时，接口解密后返回原文（响应禁止缓存），以便核对参数；证书只返回主题、序列号和有效期。密钥清空即删除，未改动不重写；证书不选文件表示保留，勾选“清除”才删除。列表、导出和操作日志不含参数内容。每个渠道配置另有“支付费率（%）”（FeeRate，0～100，最多四位小数），只记录，不参与任何计算。微信退款证书上传时用商户号作密码试读，核对含私钥及有效期，只在内存中读取。每次改动记入操作日志 params.update（只记参数名）。仅平台运营可访问。

加密主密钥 PARK_SECRET_KEY 写在缴费端与管理 API 各自的 connectionStrings.config（或同名环境变量），两站必须相同；Start-Preview.ps1 会比较两站是否一致。生产环境自行生成，不要沿用本机的值：

```powershell
$b = New-Object byte[] 32; [Security.Cryptography.RNGCryptoServiceProvider]::Create().GetBytes($b); [Convert]::ToBase64String($b)
```

更换主密钥后，已保存的密钥无法解密，需在运营端重新填写。缴费端通过 ParkPay/Services/PaySettings.cs 按“支付路由 → 已启用商户 → 参数”读取并解密，真实下单、回调和退款尚未接入。
