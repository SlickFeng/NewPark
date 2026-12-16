ALTER TABLE PP_Lot ADD DirectEnabled SMALLINT NOT NULL DEFAULT 0 CHECK (DirectEnabled IN (0,1));
ALTER TABLE PP_Lot ADD AdsEnabled SMALLINT NOT NULL DEFAULT 0 CHECK (AdsEnabled IN (0,1));
ALTER TABLE PP_Lot ADD CardEnabled SMALLINT NOT NULL DEFAULT 1 CHECK (CardEnabled IN (0,1));
ALTER TABLE PP_Lot ADD ConnectionCipher VARCHAR(8000) NULL;
ALTER TABLE PP_Account ADD PasswordHash VARCHAR(200) NULL;
ALTER TABLE PP_Account ADD SessionStamp VARCHAR(32) NULL;
ALTER TABLE PP_Account ADD LotCode VARCHAR(32) NULL;
ALTER TABLE PP_Account ADD CONSTRAINT FK_AccountLot FOREIGN KEY (LotCode) REFERENCES PP_Lot(LotCode);
UPDATE PP_Account SET LotCode=(SELECT MIN(g.LotCode) FROM PP_LotGrant g WHERE g.AccountName=PP_Account.AccountName)
WHERE AccountRole='manager' AND (SELECT COUNT(*) FROM PP_LotGrant g WHERE g.AccountName=PP_Account.AccountName)=1;
UPDATE PP_Account SET Enabled=0 WHERE AccountRole='manager' AND LotCode IS NULL;
