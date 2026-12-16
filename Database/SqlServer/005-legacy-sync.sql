-- 005：旧系统记录同步表。在云端 parkmanage 执行；只新建表和索引，不改动已有表和数据，可重复执行。
-- PP_LegacyRecord：从各车场库增量复制的旧记录（移动支付 BB_YiDongZhiFu、长期卡收费 DATA_LONGFEE、电子发票 bb_dianziliushui）。
--   主键为 车场+类型+原记录编号，重复同步不会产生重复行。
-- PP_LegacySync：每个车场、每类记录的同步进度（已同步到的原记录编号、时间、条数及最近错误）。
-- 同步由运营端“停车场详情 → 立即同步”触发，只读车场库。
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
IF DB_NAME() <> N'parkmanage'
BEGIN RAISERROR(N'请在 parkmanage 库中执行本脚本，已中止。', 16, 1); SET NOEXEC ON; END
GO
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.PP_LegacyRecord', N'U') IS NULL
BEGIN
  CREATE TABLE PP_LegacyRecord (
    LotCode VARCHAR(32) NOT NULL CONSTRAINT FK_LegacyRecordLot REFERENCES PP_Lot(LotCode),
    Kind VARCHAR(16) NOT NULL CONSTRAINT CK_LegacyRecordKind CHECK (Kind IN ('pay','card','invoice')),
    SourceId BIGINT NOT NULL,
    OccurredAt DATETIME NULL,
    Plate NVARCHAR(64) NULL,
    Amount DECIMAL(19,2) NOT NULL CONSTRAINT DF_LegacyRecordAmount DEFAULT 0,
    Discount DECIMAL(19,2) NULL,
    Method NVARCHAR(40) NULL,
    CardNo VARCHAR(32) NULL,
    StartAt DATETIME NULL,
    EndAt DATETIME NULL,
    InvoiceNo NVARCHAR(40) NULL,
    BuyerName NVARCHAR(100) NULL,
    BuyerTaxNo NVARCHAR(40) NULL,
    Note NVARCHAR(80) NULL,
    SyncedAt DATETIME NOT NULL CONSTRAINT DF_LegacyRecordSynced DEFAULT GETDATE(),
    CONSTRAINT PK_LegacyRecord PRIMARY KEY (LotCode, Kind, SourceId)
  );
  CREATE INDEX IX_LegacyRecordTime ON PP_LegacyRecord(LotCode, OccurredAt);
  CREATE INDEX IX_LegacyRecordPlate ON PP_LegacyRecord(Plate);
  PRINT N'已创建 PP_LegacyRecord';
END
ELSE PRINT N'PP_LegacyRecord 已存在，跳过';

IF OBJECT_ID(N'dbo.PP_LegacySync', N'U') IS NULL
BEGIN
  CREATE TABLE PP_LegacySync (
    LotCode VARCHAR(32) NOT NULL CONSTRAINT FK_LegacySyncLot REFERENCES PP_Lot(LotCode),
    Kind VARCHAR(16) NOT NULL CONSTRAINT CK_LegacySyncKind CHECK (Kind IN ('pay','card','invoice')),
    LastSourceId BIGINT NOT NULL CONSTRAINT DF_LegacySyncLast DEFAULT 0,
    LastSyncAt DATETIME NULL,
    LastAdded INT NOT NULL CONSTRAINT DF_LegacySyncAdded DEFAULT 0,
    LastError NVARCHAR(200) NULL,
    CONSTRAINT PK_LegacySync PRIMARY KEY (LotCode, Kind)
  );
  PRINT N'已创建 PP_LegacySync';
END
ELSE PRINT N'PP_LegacySync 已存在，跳过';

COMMIT TRANSACTION;
SELECT name FROM sys.tables WHERE name IN ('PP_LegacyRecord','PP_LegacySync') ORDER BY name;
GO
SET NOEXEC OFF;
GO
