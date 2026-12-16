-- parkmanage 云端建表脚本（SQL Server 2008 R2）。
-- 等同于 001-parkmanage.sql + 002-lot.sql + 003-provider.sql 合并后的最终结构，只用于空库。
-- 不删表、不清数据；库中已有 PP_ 表时直接中止。渠道字典随 002-data.sql 一起导入。
-- 执行：sqlcmd -S <服务器> -U <账号> -d parkmanage -b -i 001-schema.sql （或在 SSMS 中打开执行）
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
-- 检查不通过时 SET NOEXEC ON，后续语句全部跳过（SSMS 与 sqlcmd 均适用，无需 sysadmin）。
IF DB_NAME() <> N'parkmanage'
BEGIN RAISERROR(N'请在 parkmanage 库中执行本脚本，已中止。', 16, 1); SET NOEXEC ON; END
GO
IF EXISTS (SELECT 1 FROM sys.tables WHERE name LIKE N'PP[_]%')
BEGIN RAISERROR(N'parkmanage 中已有 PP_ 表，本脚本只用于空库，已中止。', 16, 1); SET NOEXEC ON; END
GO
BEGIN TRANSACTION;

CREATE TABLE PP_Lot (
 LotCode VARCHAR(32) NOT NULL CONSTRAINT PK_Lot PRIMARY KEY,
 DisplayName NVARCHAR(100) NOT NULL,
 City NVARCHAR(50) NOT NULL,
 AddressText NVARCHAR(200) NULL,
 ServicePhone VARCHAR(32) NULL,
 DatabaseRef VARCHAR(80) NOT NULL CONSTRAINT UQ_LotDatabaseRef UNIQUE,
 GraceMinutes INT NULL CHECK (GraceMinutes>=0),
 MonthlyEnabled SMALLINT NOT NULL DEFAULT 0 CHECK (MonthlyEnabled IN (0,1)),
 Enabled SMALLINT NOT NULL DEFAULT 0 CHECK (Enabled IN (0,1)),
 CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
 DirectEnabled SMALLINT NOT NULL DEFAULT 0 CHECK (DirectEnabled IN (0,1)),
 AdsEnabled SMALLINT NOT NULL DEFAULT 0 CHECK (AdsEnabled IN (0,1)),
 CardEnabled SMALLINT NOT NULL DEFAULT 1 CHECK (CardEnabled IN (0,1)),
 ConnectionCipher VARCHAR(8000) NULL,
 DatabaseType VARCHAR(16) NOT NULL DEFAULT 'sqlserver' CHECK (DatabaseType IN ('mysql','sqlserver'))
);
CREATE TABLE PP_Account (
 AccountName NVARCHAR(128) NOT NULL CONSTRAINT PK_Account PRIMARY KEY,
 DisplayName NVARCHAR(100) NOT NULL,
 AccountRole VARCHAR(16) NOT NULL CHECK (AccountRole IN ('operator','manager')),
 Enabled SMALLINT NOT NULL DEFAULT 0 CHECK (Enabled IN (0,1)),
 CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
 PasswordHash VARCHAR(200) NULL,
 SessionStamp VARCHAR(32) NULL,
 LotCode VARCHAR(32) NULL CONSTRAINT FK_AccountLot REFERENCES PP_Lot(LotCode)
);
CREATE TABLE PP_LotDomain (
 HostName VARCHAR(253) NOT NULL CONSTRAINT PK_LotDomain PRIMARY KEY,
 LotCode VARCHAR(32) NOT NULL CONSTRAINT FK_DomainLot REFERENCES PP_Lot(LotCode),
 Enabled SMALLINT NOT NULL DEFAULT 0 CHECK (Enabled IN (0,1))
);
CREATE TABLE PP_LotGrant (
 LotCode VARCHAR(32) NOT NULL CONSTRAINT FK_GrantLot REFERENCES PP_Lot(LotCode),
 AccountName NVARCHAR(128) NOT NULL CONSTRAINT FK_GrantAccount REFERENCES PP_Account(AccountName),
 CONSTRAINT PK_LotGrant PRIMARY KEY (LotCode,AccountName)
);
CREATE INDEX IX_GrantAccount ON PP_LotGrant(AccountName,LotCode);
CREATE TABLE PP_Channel (
 ChannelCode VARCHAR(24) NOT NULL CONSTRAINT PK_Channel PRIMARY KEY,
 DisplayName NVARCHAR(64) NOT NULL
);
CREATE TABLE PP_Merchant (
 LotCode VARCHAR(32) NOT NULL CONSTRAINT FK_MerchantLot REFERENCES PP_Lot(LotCode),
 MerchantKey VARCHAR(32) NOT NULL,
 ChannelCode VARCHAR(24) NOT NULL CONSTRAINT FK_MerchantChannel REFERENCES PP_Channel(ChannelCode),
 MerchantNo VARCHAR(80) NOT NULL,
 TerminalNo VARCHAR(64) NULL,
 CredentialRef VARCHAR(160) NOT NULL,
 Enabled SMALLINT NOT NULL DEFAULT 0 CHECK (Enabled IN (0,1)),
 CONSTRAINT PK_Merchant PRIMARY KEY (LotCode,MerchantKey)
);
CREATE TABLE PP_PayRoute (
 LotCode VARCHAR(32) NOT NULL,
 Wallet VARCHAR(12) NOT NULL CHECK (Wallet IN ('wechat','alipay')),
 MerchantKey VARCHAR(32) NOT NULL,
 CONSTRAINT PK_PayRoute PRIMARY KEY (LotCode,Wallet),
 CONSTRAINT FK_RouteMerchant FOREIGN KEY (LotCode,MerchantKey) REFERENCES PP_Merchant(LotCode,MerchantKey)
);
CREATE TABLE PP_PayOrder (
 OrderNo VARCHAR(64) NOT NULL CONSTRAINT PK_PayOrder PRIMARY KEY,
 LotCode VARCHAR(32) NOT NULL,
 MerchantKey VARCHAR(32) NOT NULL,
 Wallet VARCHAR(12) NOT NULL CHECK (Wallet IN ('wechat','alipay')),
 BizType VARCHAR(16) NOT NULL CHECK (BizType IN ('parking','monthly','balance')),
 SourceRef NVARCHAR(80) NOT NULL,
 RequestKey VARCHAR(80) NOT NULL,
 MonthCount INT NULL,
 Amount DECIMAL(18,2) NOT NULL CHECK (Amount>0),
 PayStatus VARCHAR(16) NOT NULL DEFAULT 'pending' CHECK (PayStatus IN ('pending','paid','closed','refunded','partial')),
 PostingStatus VARCHAR(16) NOT NULL DEFAULT 'waiting' CHECK (PostingStatus IN ('waiting','posted','failed')),
 CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
 PaidAt DATETIME NULL,
 PostedAt DATETIME NULL,
 CONSTRAINT CK_OrderMonth CHECK ((BizType='monthly' AND MonthCount IS NOT NULL AND MonthCount BETWEEN 1 AND 12) OR (BizType<>'monthly' AND MonthCount IS NULL)),
 CONSTRAINT UQ_OrderRequest UNIQUE (LotCode,RequestKey),
 CONSTRAINT UQ_OrderMerchant UNIQUE (LotCode,MerchantKey,OrderNo),
 CONSTRAINT FK_OrderMerchant FOREIGN KEY (LotCode,MerchantKey) REFERENCES PP_Merchant(LotCode,MerchantKey)
);
CREATE INDEX IX_OrderLotTime ON PP_PayOrder(LotCode,CreatedAt);
CREATE INDEX IX_OrderPosting ON PP_PayOrder(PayStatus,PostingStatus,CreatedAt);
CREATE TABLE PP_Payment (
 LotCode VARCHAR(32) NOT NULL,
 MerchantKey VARCHAR(32) NOT NULL,
 OrderNo VARCHAR(64) NOT NULL CONSTRAINT PK_Payment PRIMARY KEY,
 GatewayTxn VARCHAR(100) NOT NULL,
 ReceivedAmount DECIMAL(18,2) NOT NULL CHECK (ReceivedAmount>0),
 ConfirmedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
 CONSTRAINT UQ_PaymentTxn UNIQUE (LotCode,MerchantKey,GatewayTxn),
 CONSTRAINT FK_PaymentOrder FOREIGN KEY (LotCode,MerchantKey,OrderNo) REFERENCES PP_PayOrder(LotCode,MerchantKey,OrderNo)
);
CREATE TABLE PP_Callback (
 EventId VARCHAR(64) NOT NULL CONSTRAINT PK_Callback PRIMARY KEY,
 OrderNo VARCHAR(64) NOT NULL CONSTRAINT FK_CallbackOrder REFERENCES PP_PayOrder(OrderNo),
 Verified SMALLINT NOT NULL CHECK (Verified IN (0,1)),
 ResultCode VARCHAR(40) NOT NULL,
 ReceivedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IX_CallbackOrder ON PP_Callback(OrderNo,ReceivedAt);
CREATE TABLE PP_Refund (
 RefundNo VARCHAR(64) NOT NULL CONSTRAINT PK_Refund PRIMARY KEY,
 OrderNo VARCHAR(64) NOT NULL CONSTRAINT FK_RefundPayment REFERENCES PP_Payment(OrderNo),
 Amount DECIMAL(18,2) NOT NULL CHECK (Amount>0),
 RefundStatus VARCHAR(16) NOT NULL DEFAULT 'pending' CHECK (RefundStatus IN ('pending','success','failed')),
 CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IX_RefundOrder ON PP_Refund(OrderNo);
CREATE TABLE PP_InvoiceProfile (
 LotCode VARCHAR(32) NOT NULL CONSTRAINT PK_InvoiceProfile PRIMARY KEY CONSTRAINT FK_InvoiceProfileLot REFERENCES PP_Lot(LotCode),
 SellerName NVARCHAR(160) NOT NULL,
 TaxNo VARCHAR(40) NOT NULL,
 ProviderCode VARCHAR(24) NOT NULL,
 CredentialRef VARCHAR(160) NOT NULL,
 Enabled SMALLINT NOT NULL DEFAULT 0 CHECK (Enabled IN (0,1))
);
CREATE TABLE PP_Invoice (
 OrderNo VARCHAR(64) NOT NULL CONSTRAINT PK_Invoice PRIMARY KEY CONSTRAINT FK_InvoicePayment REFERENCES PP_Payment(OrderNo),
 RequestNo VARCHAR(64) NOT NULL CONSTRAINT UQ_InvoiceRequest UNIQUE,
 InvoiceNo VARCHAR(64) NULL,
 InvoiceStatus VARCHAR(16) NOT NULL DEFAULT 'pending' CHECK (InvoiceStatus IN ('pending','issued','failed','void')),
 Amount DECIMAL(18,2) NOT NULL CHECK (Amount>0),
 CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
 IssuedAt DATETIME NULL
);
CREATE TABLE PP_AdSlot (
 LotCode VARCHAR(32) NOT NULL CONSTRAINT FK_AdSlotLot REFERENCES PP_Lot(LotCode),
 Placement VARCHAR(24) NOT NULL CHECK (Placement IN ('home','success')),
 NetworkCode VARCHAR(40) NOT NULL,
 UnitCode VARCHAR(100) NOT NULL,
 Enabled SMALLINT NOT NULL DEFAULT 0 CHECK (Enabled IN (0,1)),
 CONSTRAINT PK_AdSlot PRIMARY KEY (LotCode,Placement)
);
CREATE TABLE PP_AdDaily (
 LotCode VARCHAR(32) NOT NULL,
 Placement VARCHAR(24) NOT NULL,
 StatDay DATE NOT NULL,
 Impressions BIGINT NOT NULL DEFAULT 0 CHECK (Impressions>=0),
 Clicks BIGINT NOT NULL DEFAULT 0 CHECK (Clicks>=0),
 Revenue DECIMAL(18,4) NOT NULL DEFAULT 0,
 CONSTRAINT PK_AdDaily PRIMARY KEY (LotCode,Placement,StatDay),
 CONSTRAINT FK_AdDailySlot FOREIGN KEY (LotCode,Placement) REFERENCES PP_AdSlot(LotCode,Placement)
);
CREATE TABLE PP_Audit (
 EventId VARCHAR(64) NOT NULL CONSTRAINT PK_Audit PRIMARY KEY,
 AccountName NVARCHAR(128) NOT NULL,
 LotCode VARCHAR(32) NULL,
 ActionCode VARCHAR(64) NOT NULL,
 TargetRef NVARCHAR(100) NOT NULL,
 CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IX_AuditLotTime ON PP_Audit(LotCode,CreatedAt);

COMMIT TRANSACTION;
PRINT N'parkmanage 建表完成，共 16 张 PP_ 表。';
GO
SET NOEXEC OFF;
GO
