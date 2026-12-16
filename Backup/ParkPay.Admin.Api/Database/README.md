# parkmanage 运营管理库

本机 MySQL 已停用，运营库迁至云端 SQL Server 2008 R2，迁移脚本与步骤见 [SqlServer/README.md](SqlServer/README.md)。以下为原本机 MySQL 的历史脚本，新库不再逐个执行。winplus 仅用于车场业务。以下脚本只针对空库，无删除、清空或升级操作。

- 001-parkmanage.sql 使用 SQL Server 2008 R2 兼容语法，尚未在真实 SQL Server 验证。MySQL 8 使用 utf8mb4 和 InnoDB，执行时把 NVARCHAR( 替换为 VARCHAR(，把 Unicode 字面量前缀 N' 改为 '。需 MySQL 8.0.16 及以上以强制执行 CHECK。末尾只初始化渠道字典。
- 在基础表之后执行 002-lot.sql 一次。增加直付、广告、卡号开关以及加密连接和单场登录字段。原有多场负责人将停用，需核对后重新开户。
- 执行 003-provider.sql 一次。默认 sqlserver，已有 MySQL 车场按编码更新 DatabaseType 为 mysql。本机 winplus 已迁移。
- local-preview.sql 仅限本机 MySQL。添加 local-preview 账号、winplus 停车场及授权，不提供密码或生产域名。调用 Start-Preview.ps1 前配置 PARK_DB_winplus。可单独传入 PARK_MANAGE_DB，否则本机脚本复用本机 MySQL 登录并将数据库切换为 parkmanage。
- API 读取 PP_Account、PP_LotGrant 和 PP_Lot。operator 从 PP_LotGrant 取得范围，manager 只使用 PP_Account.LotCode，忽略旧授权表。DatabaseRef 只存 PARK_DB_ 加停车场编码。CredentialRef 只存外部凭据索引。域名按小写、不含协议路径及端口保存。

| 用途 | 表 |
| --- | --- |
| 账号、停车场、域名、授权 | PP_Account、PP_Lot、PP_LotDomain、PP_LotGrant |
| 支付渠道、商户、钱包路由 | PP_Channel、PP_Merchant、PP_PayRoute |
| 订单、付款确认、回调记录、退款 | PP_PayOrder、PP_Payment、PP_Callback、PP_Refund |
| 诺诺等开票服务配置、开票记录 | PP_InvoiceProfile、PP_Invoice |
| 广告位、每日收益 | PP_AdSlot、PP_AdDaily |
| 运营操作追溯 | PP_Audit |

订单分 parking 临停、monthly 月卡、balance 储值，金额为人民币元。PayStatus 与 PostingStatus 分别追踪支付与车场入账。商户和订单归属使用复合外键。每场的 RequestKey 去重，付款确认按商户流水号去重。后续支付服务仍须验证签名、金额和退款累计上限，采用参数化 SQL 与事务，不使用存储过程。现有三类历史报表仍从各自业务库读取，不在本库复制流水。



## 车场数据库

管理库仍由构建配置决定。每个车场独立选择 sqlserver 或 mysql，允许远程主机名和 IP。连接串保存时使用 DPAPI 加密，留空沿用原值，切换类型须重新填写。POST /ops/connection 仅供运营人员，使用 DatabaseType、LotCode、ConnectionString。留空时仅可测试已授权同类型的已有配置。测试只执行 SELECT 1，不保存，不验证业务表。正式发布需同时复制 MySqlConnector 及其依赖。

- SQL Server 示例：Server=tcp:db.example.com,1433;Database=parking;User ID=park;Password=…;Encrypt=True;TrustServerCertificate=False;
- MySQL 示例：Server=db.example.com;Port=3306;Database=parking;User ID=park;Password=…;SslMode=VerifyFull;
