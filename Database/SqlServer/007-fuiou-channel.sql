-- 007：支付渠道“直付”更名为“上海富友”。在云端 parkmanage 执行；只改显示名称，渠道编码 zhifu 不变，已有商户和路由不受影响。可重复执行。
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
IF DB_NAME() <> N'parkmanage'
BEGIN RAISERROR(N'请在 parkmanage 库中执行本脚本，已中止。', 16, 1); SET NOEXEC ON; END
GO
BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM PP_Channel WHERE ChannelCode = 'zhifu')
  PRINT N'未找到渠道 zhifu，跳过';
ELSE IF EXISTS (SELECT 1 FROM PP_Channel WHERE ChannelCode = 'zhifu' AND DisplayName = N'上海富友')
  PRINT N'渠道 zhifu 已是“上海富友”，跳过';
ELSE
BEGIN
  UPDATE PP_Channel SET DisplayName = N'上海富友' WHERE ChannelCode = 'zhifu';
  PRINT N'渠道 zhifu 已更名为“上海富友”';
END

COMMIT TRANSACTION;
GO
