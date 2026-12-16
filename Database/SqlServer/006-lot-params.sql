-- 006：支付商户与开票参数表。在云端 parkmanage 执行；新建一张表，并把商户、开票企业的“凭据变量名”改为选填。可重复执行。
-- PP_LotParam：按 车场 + 范围 + 参数名 保存运营端填写的渠道参数。
--   范围 Scope：'merchant:商户编码' 为收款商户参数（AppID、签名密钥等），'invoice' 为本场开票参数（诺诺 appKey 等）。
--   普通参数写 ParamValue；密钥、证书只写 SecretCipher（AES-256 + HMAC 加密，主密钥 PARK_SECRET_KEY 在两个站点的配置文件中，不在数据库）。
-- 不删除、不改写已有数据。
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
IF DB_NAME() <> N'parkmanage'
BEGIN RAISERROR(N'请在 parkmanage 库中执行本脚本，已中止。', 16, 1); SET NOEXEC ON; END
GO
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.PP_LotParam', N'U') IS NULL
BEGIN
  CREATE TABLE PP_LotParam (
    LotCode VARCHAR(32) NOT NULL CONSTRAINT FK_LotParamLot REFERENCES PP_Lot(LotCode),
    Scope VARCHAR(48) NOT NULL,
    ParamKey VARCHAR(40) NOT NULL,
    ParamValue NVARCHAR(2000) NULL,
    SecretCipher VARCHAR(MAX) NULL,
    UpdatedAt DATETIME NOT NULL CONSTRAINT DF_LotParamUpdated DEFAULT GETDATE(),
    UpdatedBy VARCHAR(128) NULL,
    CONSTRAINT PK_LotParam PRIMARY KEY (LotCode, Scope, ParamKey),
    CONSTRAINT CK_LotParamValue CHECK (ParamValue IS NULL OR SecretCipher IS NULL)
  );
  PRINT N'已创建 PP_LotParam';
END
ELSE PRINT N'PP_LotParam 已存在，跳过';

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.PP_Merchant') AND name = N'CredentialRef' AND is_nullable = 0)
BEGIN
  ALTER TABLE PP_Merchant ALTER COLUMN CredentialRef VARCHAR(160) NULL;
  PRINT N'PP_Merchant.CredentialRef 已改为选填';
END

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.PP_InvoiceProfile') AND name = N'CredentialRef' AND is_nullable = 0)
BEGIN
  ALTER TABLE PP_InvoiceProfile ALTER COLUMN CredentialRef VARCHAR(160) NULL;
  PRINT N'PP_InvoiceProfile.CredentialRef 已改为选填';
END

COMMIT TRANSACTION;
GO
