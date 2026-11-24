/*
  Ordinacija: widen "Dijagnoza" (acDG), "Terapija" (acTH) and "Kontrola" (acKontrola) to 2000 characters.

  Today acDG is 500 and acTH / acKontrola are 255. After this script all three allow up to 2000 characters,
  which is what the application checks (MedicalReportLimits). "Anamneza" (varchar(MAX)) and "Opis" (text)
  have no practical limit and are not touched.

  HOW TO RUN
    1. Open it in SQL Server Management Studio (or run it with sqlcmd) connected to the server.
    2. Run it on the dev server first, check the result, then run it on the clinic server.
    3. Run it BEFORE installing the new application version on the clinic PCs. The new version accepts 2000
       characters in these three fields; until the columns are widened, the database still rejects longer text
       (more than 500 in Dijagnoza, more than 255 in Terapija and Kontrola).

  SAFETY
    - Widening a varchar column does not change or lose any existing data.
    - The script keeps each column's own collation and keeps it nullable, as it is now.
    - It is safe to run more than once: a column that is already 2000 or wider is left alone.
    - Everything happens in one transaction; if anything fails, nothing is changed.
    - A last query shows the resulting column sizes.
*/

USE Ordinacija;
GO

SET XACT_ABORT ON;
SET NOCOUNT ON;

IF OBJECT_ID(N'dbo._css_Nalaz', N'U') IS NULL
    THROW 50000, 'Table dbo._css_Nalaz was not found. Check that this runs in the Ordinacija database.', 1;

BEGIN TRANSACTION;

DECLARE @columns TABLE (name sysname NOT NULL);
INSERT INTO @columns (name) VALUES (N'acDG'), (N'acTH'), (N'acKontrola');

DECLARE @column sysname, @collation sysname, @sql nvarchar(max);

DECLARE column_cursor CURSOR LOCAL FAST_FORWARD FOR SELECT name FROM @columns;
OPEN column_cursor;
FETCH NEXT FROM column_cursor INTO @column;

WHILE @@FETCH_STATUS = 0
BEGIN
    SET @collation = NULL;

    -- varchar (system_type_id 167) that is still narrower than 2000 characters
    SELECT @collation = c.collation_name
    FROM sys.columns AS c
    WHERE c.object_id = OBJECT_ID(N'dbo._css_Nalaz')
      AND c.name = @column
      AND c.system_type_id = 167
      AND c.max_length BETWEEN 1 AND 1999;

    IF @collation IS NOT NULL
    BEGIN
        SET @sql = N'ALTER TABLE dbo._css_Nalaz ALTER COLUMN ' + QUOTENAME(@column)
                 + N' varchar(2000) COLLATE ' + @collation + N' NULL;';
        EXEC sp_executesql @sql;
        PRINT 'Widened ' + @column + ' to varchar(2000).';
    END
    ELSE
        PRINT @column + ' is already 2000 characters or wider, or is not a varchar: left as it is.';

    FETCH NEXT FROM column_cursor INTO @column;
END

CLOSE column_cursor;
DEALLOCATE column_cursor;

COMMIT TRANSACTION;
GO

-- Result: acDG, acTH and acKontrola should all show 2000.
SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = '_css_Nalaz' AND COLUMN_NAME IN ('acDG', 'acTH', 'acKontrola')
ORDER BY ORDINAL_POSITION;
GO
