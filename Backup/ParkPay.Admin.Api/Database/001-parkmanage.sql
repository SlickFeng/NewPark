-- Empty parkmanage only. SQL Server 2008 R2 uses NVARCHAR.
-- MySQL 8: use VARCHAR in utf8mb4 database instead of national utf8mb3.
CREATE TABLE PP_Account (
 AccountName NVARCHAR(128) NOT NULL PRIMARY KEY,
 DisplayName NVARCHAR(100) NOT NULL,
 AccountRole VARCHAR(16) NOT NULL CHECK (AccountRole IN ('operator','manager')),
 Enabled SMALLINT NOT NULL DEFAULT 0 CHECK (Enabled IN (0,1)),
 CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE TABLE PP_Lot (
 LotCode VARCHAR(32) NOT NULL PRIMARY KEY,
 DisplayName NVARCHAR(100) NOT NULL,
 City NVARCHAR(50) NOT NULL,
 AddressText NVARCHAR(200) NULL,
 ServicePhone VARCHAR(32) NULL,
 DatabaseRef VARCHAR(80) NOT NULL UNIQUE,
 GraceMinutes INT NULL CHECK (GraceMinutes>=0),
 MonthlyEnabled SMALLINT NOT NULL DEFAULT 0 CHECK (MonthlyEnabled IN (0,1)),
 Enabled SMALLINT NOT NULL DEFAULT 0 CHECK (Enabled IN (0,1)),
 CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE TABLE PP_LotDomain (
 HostName VARCHAR(253) NOT NULL PRIMARY KEY,
 LotCode VARCHAR(32) NOT NULL,
 Enabled SMALLINT NOT NULL DEFAULT 0 CHECK (Enabled IN (0,1)),
 FOREIGN KEY (LotCode) REFERENCES PP_Lot(LotCode)
);
CREATE TABLE PP_LotGrant (
 LotCode VARCHAR(32) NOT NULL,
 AccountName NVARCHAR(128) NOT NULL,
 PRIMARY KEY (LotCode,AccountName),
 FOREIGN KEY (LotCode) REFERENCES PP_Lot(LotCode),
 FOREIGN KEY (AccountName) REFERENCES PP_Account(AccountName)
);
CREATE INDEX IX_GrantAccount ON PP_LotGrant(AccountName,LotCode);
CREATE TABLE PP_Channel (
 ChannelCode VARCHAR(24) NOT NULL PRIMARY KEY,
 DisplayName NVARCHAR(64) NOT NULL
);
CREATE TABLE PP_Merchant (
 LotCode VARCHAR(32) NOT NULL,
 MerchantKey VARCHAR(32) NOT NULL,
 ChannelCode VARCHAR(24) NOT NULL,
 MerchantNo VARCHAR(80) NOT NULL,
 TerminalNo VARCHAR(64) NULL,
 CredentialRef VARCHAR(160) NOT NULL,
 Enabled SMALLINT NOT NULL DEFAULT 0 CHECK (Enabled IN (0,1)),
 PRIMARY KEY (LotCode,MerchantKey),
 FOREIGN KEY (LotCode) REFERENCES PP_Lot(LotCode),
 FOREIGN KEY (ChannelCode) REFERENCES PP_Channel(ChannelCode)
);
CREATE TABLE PP_PayRoute (
 LotCode VARCHAR(32) NOT NULL,
 Wallet VARCHAR(12) NOT NULL CHECK (Wallet IN ('wechat','alipay')),
 MerchantKey VARCHAR(32) NOT NULL,
 PRIMARY KEY (LotCode,Wallet),
 FOREIGN KEY (LotCode,MerchantKey) REFERENCES PP_Merchant(LotCode,MerchantKey)
);
CREATE TABLE PP_PayOrder (
 OrderNo VARCHAR(64) NOT NULL PRIMARY KEY,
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
 CHECK ((BizType='monthly' AND MonthCount IS NOT NULL AND MonthCount BETWEEN 1 AND 12) OR (BizType<>'monthly' AND MonthCount IS NULL)),
 UNIQUE (LotCode,RequestKey),
 UNIQUE (LotCode,MerchantKey,OrderNo),
 FOREIGN KEY (LotCode,MerchantKey) REFERENCES PP_Merchant(LotCode,MerchantKey)
);
CREATE INDEX IX_OrderLotTime ON PP_PayOrder(LotCode,CreatedAt);
CREATE INDEX IX_OrderPosting ON PP_PayOrder(PayStatus,PostingStatus,CreatedAt);
CREATE TABLE PP_Payment (
 LotCode VARCHAR(32) NOT NULL,
 MerchantKey VARCHAR(32) NOT NULL,
 OrderNo VARCHAR(64) NOT NULL PRIMARY KEY,
 GatewayTxn VARCHAR(100) NOT NULL,
 ReceivedAmount DECIMAL(18,2) NOT NULL CHECK (ReceivedAmount>0),
 ConfirmedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
 UNIQUE (LotCode,MerchantKey,GatewayTxn),
 FOREIGN KEY (LotCode,MerchantKey,OrderNo) REFERENCES PP_PayOrder(LotCode,MerchantKey,OrderNo)
);
CREATE TABLE PP_Callback (
 EventId VARCHAR(64) NOT NULL PRIMARY KEY,
 OrderNo VARCHAR(64) NOT NULL,
 Verified SMALLINT NOT NULL CHECK (Verified IN (0,1)),
 ResultCode VARCHAR(40) NOT NULL,
 ReceivedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
 FOREIGN KEY (OrderNo) REFERENCES PP_PayOrder(OrderNo)
);
CREATE INDEX IX_CallbackOrder ON PP_Callback(OrderNo,ReceivedAt);
CREATE TABLE PP_Refund (
 RefundNo VARCHAR(64) NOT NULL PRIMARY KEY,
 OrderNo VARCHAR(64) NOT NULL,
 Amount DECIMAL(18,2) NOT NULL CHECK (Amount>0),
 RefundStatus VARCHAR(16) NOT NULL DEFAULT 'pending' CHECK (RefundStatus IN ('pending','success','failed')),
 CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
 FOREIGN KEY (OrderNo) REFERENCES PP_Payment(OrderNo)
);
CREATE INDEX IX_RefundOrder ON PP_Refund(OrderNo);
CREATE TABLE PP_InvoiceProfile (
 LotCode VARCHAR(32) NOT NULL PRIMARY KEY,
 SellerName NVARCHAR(160) NOT NULL,
 TaxNo VARCHAR(40) NOT NULL,
 ProviderCode VARCHAR(24) NOT NULL,
 CredentialRef VARCHAR(160) NOT NULL,
 Enabled SMALLINT NOT NULL DEFAULT 0 CHECK (Enabled IN (0,1)),
 FOREIGN KEY (LotCode) REFERENCES PP_Lot(LotCode)
);
CREATE TABLE PP_Invoice (
 OrderNo VARCHAR(64) NOT NULL PRIMARY KEY,
 RequestNo VARCHAR(64) NOT NULL UNIQUE,
 InvoiceNo VARCHAR(64) NULL,
 InvoiceStatus VARCHAR(16) NOT NULL DEFAULT 'pending' CHECK (InvoiceStatus IN ('pending','issued','failed','void')),
 Amount DECIMAL(18,2) NOT NULL CHECK (Amount>0),
 CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
 IssuedAt DATETIME NULL,
 FOREIGN KEY (OrderNo) REFERENCES PP_Payment(OrderNo)
);
CREATE TABLE PP_AdSlot (
 LotCode VARCHAR(32) NOT NULL,
 Placement VARCHAR(24) NOT NULL CHECK (Placement IN ('home','success')),
 NetworkCode VARCHAR(40) NOT NULL,
 UnitCode VARCHAR(100) NOT NULL,
 Enabled SMALLINT NOT NULL DEFAULT 0 CHECK (Enabled IN (0,1)),
 PRIMARY KEY (LotCode,Placement),
 FOREIGN KEY (LotCode) REFERENCES PP_Lot(LotCode)
);
CREATE TABLE PP_AdDaily (
 LotCode VARCHAR(32) NOT NULL,
 Placement VARCHAR(24) NOT NULL,
 StatDay DATE NOT NULL,
 Impressions BIGINT NOT NULL DEFAULT 0 CHECK (Impressions>=0),
 Clicks BIGINT NOT NULL DEFAULT 0 CHECK (Clicks>=0),
 Revenue DECIMAL(18,4) NOT NULL DEFAULT 0,
 PRIMARY KEY (LotCode,Placement,StatDay),
 FOREIGN KEY (LotCode,Placement) REFERENCES PP_AdSlot(LotCode,Placement)
);
CREATE TABLE PP_Audit (
 EventId VARCHAR(64) NOT NULL PRIMARY KEY,
 AccountName NVARCHAR(128) NOT NULL,
 LotCode VARCHAR(32) NULL,
 ActionCode VARCHAR(64) NOT NULL,
 TargetRef NVARCHAR(100) NOT NULL,
 CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IX_AuditLotTime ON PP_Audit(LotCode,CreatedAt);
INSERT INTO PP_Channel(ChannelCode,DisplayName) VALUES
('wechat',N'微信官方支付'),('zhifu',N'直付'),('nongshang',N'农商行'),('abc',N'农业银行');
