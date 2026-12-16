-- Local MySQL only. No production routing or merchant credentials.
START TRANSACTION;
INSERT INTO PP_Account(AccountName,DisplayName,AccountRole,Enabled) VALUES ('local-preview','本机预览','operator',1);
INSERT INTO PP_Lot(LotCode,DisplayName,City,DatabaseRef,DatabaseType,Enabled) VALUES ('winplus','本机同步库','广州市','PARK_DB_winplus','mysql',1);
INSERT INTO PP_LotGrant(LotCode,AccountName) VALUES ('winplus','local-preview');
COMMIT;

