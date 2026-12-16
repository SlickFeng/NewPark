-- 009：旧记录同步日志。在云端 parkmanage 执行；只新建表，不改动已有数据，可重复执行。
-- PP_LegacySyncLog：每次同步、每类记录一行，记录同步时间、操作人、读取条数、新增和更新条数及错误，不含同步内容。
-- 运营端“已同步旧记录”页面显示本表。
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
IF DB_NAME() <> N'parkmanage'
BEGIN RAISERROR(N'请在 parkmanage 库中执行本脚本，已中止。', 16, 1); SET NOEXEC ON; END
GO
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.PP_LegacySyncLog', N'U') IS NULL
BEGIN
  CREATE TABLE PP_LegacySyncLog (
    RunId CHAR(32) NOT NULL,
    Kind VARCHAR(16) NOT NULL CONSTRAINT CK_LegacySyncLogKind CHECK (Kind IN ('order','pay','card','invoice')),
    LotCode VARCHAR(32) NOT NULL CONSTRAINT FK_LegacySyncLogLot REFERENCES PP_Lot(LotCode),
    AccountName VARCHAR(64) NULL,
    FullScan SMALLINT NOT NULL CONSTRAINT DF_LegacySyncLogFull DEFAULT 0,
    StartedAt DATETIME NOT NULL,
    FinishedAt DATETIME NOT NULL CONSTRAINT DF_LegacySyncLogFinished DEFAULT GETDATE(),
    Scanned INT NOT NULL CONSTRAINT DF_LegacySyncLogScanned DEFAULT 0,
    Added INT NOT NULL CONSTRAINT DF_LegacySyncLogAdded DEFAULT 0,
    Updated INT NOT NULL CONSTRAINT DF_LegacySyncLogUpdated DEFAULT 0,
    LastSourceId BIGINT NULL,
    LastError NVARCHAR(200) NULL,
    CONSTRAINT PK_LegacySyncLog PRIMARY KEY (RunId, Kind)
  );
  CREATE INDEX IX_LegacySyncLogTime ON PP_LegacySyncLog(LotCode, FinishedAt);
  PRINT N'已创建 PP_LegacySyncLog';
END
ELSE PRINT N'PP_LegacySyncLog 已存在，跳过';

COMMIT TRANSACTION;
SELECT name FROM sys.tables WHERE name = 'PP_LegacySyncLog';
GO
SET NOEXEC OFF;
GO
