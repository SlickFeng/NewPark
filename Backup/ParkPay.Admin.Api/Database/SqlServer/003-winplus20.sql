-- 可选：登记云端车场测试库 winplus20（SQL Server），并授权给本机预览运营账号 local-preview。
-- 在 001-schema.sql、002-data.sql 之后于 parkmanage 执行。可重复执行，已存在则跳过。
-- 连接串不写入本脚本：在 ParkPay.Admin.Api/Site/connectionStrings.config 中填写 PARK_DB_winplus20，
-- 或在运营端“停车场 > 编辑”中录入连接（保存时加密）。
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
IF DB_NAME() <> N'parkmanage'
BEGIN RAISERROR(N'请在 parkmanage 库中执行本脚本，已中止。', 16, 1); SET NOEXEC ON; END
GO
BEGIN TRANSACTION;
IF NOT EXISTS (SELECT 1 FROM PP_Lot WHERE LotCode='winplus20')
    INSERT INTO PP_Lot (LotCode,DisplayName,City,DatabaseRef,DatabaseType,Enabled,MonthlyEnabled,CardEnabled)
    VALUES ('winplus20',N'云端测试库',N'广州市','PARK_DB_winplus20','sqlserver',1,1,1);
IF EXISTS (SELECT 1 FROM PP_Account WHERE AccountName=N'local-preview')
   AND NOT EXISTS (SELECT 1 FROM PP_LotGrant WHERE LotCode='winplus20' AND AccountName=N'local-preview')
    INSERT INTO PP_LotGrant (LotCode,AccountName) VALUES ('winplus20',N'local-preview');
-- 本机 MySQL 已停用。确认后可取消下一行注释，停用原本机样本车场 winplus：
-- UPDATE PP_Lot SET Enabled=0 WHERE LotCode='winplus' AND DatabaseType='mysql';
COMMIT TRANSACTION;
SELECT LotCode,DisplayName,DatabaseType,DatabaseRef,Enabled FROM PP_Lot ORDER BY LotCode;
GO
SET NOEXEC OFF;
GO
