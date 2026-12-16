-- 008：旧系统支付订单同步。在云端 parkmanage 执行；只新建表、加列、放宽同步类型约束，不改动已有数据，可重复执行。
-- 旧系统三张表的关系（反编译四套旧部署核对）：
--   M_Order：缴费页下单时写入（订单号 CZ+时间+随机数，IsSet=-10 待支付），支付回调成功后由存储过程改为 IsSet=10。
--   BB_YiDongZhiFu：支付成功后写入的车场支付流水，s_BeiZhu 为订单号，s_ShuoMing 为渠道交易号。
--   bb_dianziliushui：开票成功后写入的电子发票流水，beizhu1 为订单号。
-- PP_LegacyOrder：从各车场 M_Order 复制的订单，以原 OrderGuid 为键（农商行版本支付后会改写订单号）。
-- PP_LegacyRecord.OrderNo：支付流水、发票流水对应的订单号，用于三者关联。
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
IF DB_NAME() <> N'parkmanage'
BEGIN RAISERROR(N'请在 parkmanage 库中执行本脚本，已中止。', 16, 1); SET NOEXEC ON; END
GO
IF OBJECT_ID(N'dbo.PP_LegacyRecord', N'U') IS NULL OR OBJECT_ID(N'dbo.PP_LegacySync', N'U') IS NULL
BEGIN RAISERROR(N'请先执行 005-legacy-sync.sql，已中止。', 16, 1); SET NOEXEC ON; END
GO
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.PP_LegacyRecord', N'OrderNo') IS NULL
BEGIN
  ALTER TABLE PP_LegacyRecord ADD OrderNo NVARCHAR(64) NULL;
  PRINT N'PP_LegacyRecord 已增加 OrderNo 列';
END
ELSE PRINT N'PP_LegacyRecord.OrderNo 已存在，跳过';

IF OBJECT_ID(N'dbo.PP_LegacyOrder', N'U') IS NULL
BEGIN
  CREATE TABLE PP_LegacyOrder (
    LotCode VARCHAR(32) NOT NULL CONSTRAINT FK_LegacyOrderLot REFERENCES PP_Lot(LotCode),
    OrderGuid VARCHAR(64) NOT NULL,
    OrderNo NVARCHAR(64) NOT NULL,
    OrderType VARCHAR(16) NULL,
    Plate NVARCHAR(64) NULL,
    CardNo NVARCHAR(50) NULL,
    Amount DECIMAL(19,2) NOT NULL CONSTRAINT DF_LegacyOrderAmount DEFAULT 0,
    Discount DECIMAL(19,2) NULL,
    DiscountMinutes DECIMAL(19,2) NULL,
    Months INT NULL,
    EnteredAt DATETIME NULL,
    ChargedAt DATETIME NULL,
    CreatedAt DATETIME NULL,
    LegacyStatus INT NULL,
    SyncedAt DATETIME NOT NULL CONSTRAINT DF_LegacyOrderSynced DEFAULT GETDATE(),
    UpdatedAt DATETIME NULL,
    CONSTRAINT PK_LegacyOrder PRIMARY KEY (LotCode, OrderGuid)
  );
  CREATE INDEX IX_LegacyOrderTime ON PP_LegacyOrder(LotCode, CreatedAt);
  CREATE INDEX IX_LegacyOrderNo ON PP_LegacyOrder(OrderNo);
  PRINT N'已创建 PP_LegacyOrder';
END
ELSE PRINT N'PP_LegacyOrder 已存在，跳过';

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_LegacySyncKind' AND definition NOT LIKE N'%order%')
BEGIN
  ALTER TABLE PP_LegacySync DROP CONSTRAINT CK_LegacySyncKind;
  ALTER TABLE PP_LegacySync ADD CONSTRAINT CK_LegacySyncKind CHECK (Kind IN ('pay','card','invoice','order'));
  PRINT N'PP_LegacySync 同步类型已增加 order';
END
ELSE PRINT N'PP_LegacySync 同步类型已包含 order，跳过';

COMMIT TRANSACTION;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LegacyRecordOrder' AND object_id = OBJECT_ID(N'dbo.PP_LegacyRecord'))
  CREATE INDEX IX_LegacyRecordOrder ON PP_LegacyRecord(OrderNo);
GO
SELECT name FROM sys.tables WHERE name IN ('PP_LegacyOrder','PP_LegacyRecord','PP_LegacySync') ORDER BY name;
GO
SET NOEXEC OFF;
GO
