-- 004：停用从本机 MySQL 迁移过来的旧车场 winplus（本机 MySQL 已不再使用）。
-- 在云端 parkmanage 执行。只把启用标记改为 0，不删除车场、域名、授权或任何历史数据；可重复执行。
-- 停用后：运营端不再列出该车场，绑定该车场的负责人账号不能登录，其域名不再被缴费端识别。
-- 如需恢复：UPDATE PP_Lot SET Enabled=1 WHERE LotCode='winplus';
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
IF DB_NAME() <> N'parkmanage'
BEGIN RAISERROR(N'请在 parkmanage 库中执行本脚本，已中止。', 16, 1); SET NOEXEC ON; END
GO
BEGIN TRANSACTION;

UPDATE PP_Lot SET Enabled=0
WHERE LotCode='winplus' AND Enabled=1;
PRINT N'停用车场 winplus：' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' 行（0 表示已停用或不存在）';

UPDATE PP_LotDomain SET Enabled=0
WHERE LotCode='winplus' AND Enabled=1;
PRINT N'停用 winplus 的域名：' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' 行';

COMMIT TRANSACTION;
SELECT LotCode,DisplayName,DatabaseType,Enabled FROM PP_Lot ORDER BY LotCode;
GO
SET NOEXEC OFF;
GO
