-- Existing production databases use SQL Server. Set MySQL lots explicitly after migration.
ALTER TABLE PP_Lot ADD DatabaseType VARCHAR(16) NOT NULL DEFAULT 'sqlserver'
    CHECK (DatabaseType IN ('mysql','sqlserver'));
