-- Goes to: src/Migrations/Scripts/2026120702_Samples.sql, written by scripts/scaffold.mjs unless --no-sample. Replace: nothing.
-- BR-12: the reference feature's table, as its EF mapping expects it. Named yyyyMMddNN_Description.sql with the prefix after
-- the first script's, and never edited once merged: a change is a new script with the next prefix.

CREATE TABLE dbo.Samples
(
    Id uniqueidentifier NOT NULL CONSTRAINT PK_Samples PRIMARY KEY,
    Name nvarchar(100) NOT NULL,
    AddedAt datetimeoffset(7) NOT NULL
);
