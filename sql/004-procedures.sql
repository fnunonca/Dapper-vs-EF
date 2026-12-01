-- Restores the reserved write partition of dbo.Products to its known initial state.
-- The layout below mirrors DapperVsEf.Contracts.WritePartition; keep both in sync.
-- @CategoryId = NULL restores every reserved category.
CREATE OR ALTER PROCEDURE dbo.RestoreWritePartition
    @CategoryId int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Layout TABLE (CategoryId int NOT NULL PRIMARY KEY, FirstId int NOT NULL, RowCnt int NOT NULL);
    INSERT INTO @Layout (CategoryId, FirstId, RowCnt)
    VALUES (9100, 1000100001, 100),   -- set-based update, 100 rows
           (9101, 1000200001, 1000),  -- set-based update, 1,000 rows
           (9200, 1000300001, 100),   -- set-based delete, 100 rows
           (9201, 1000400001, 1000),  -- set-based delete, 1,000 rows
           (9300, 1000500001, 1),     -- single update
           (9400, 0, 0),              -- single insert (starts empty)
           (9401, 0, 0);              -- batch insert (starts empty)

    BEGIN TRANSACTION;

    DELETE FROM dbo.Products
    WHERE CategoryId IN (SELECT CategoryId FROM @Layout WHERE @CategoryId IS NULL OR CategoryId = @CategoryId);

    SET IDENTITY_INSERT dbo.Products ON;

    INSERT INTO dbo.Products (Id, Name, CategoryId, Price, Stock)
    SELECT l.FirstId + n.N,
           CONCAT(N'Write ', l.CategoryId, N'-', n.N),
           l.CategoryId,
           CAST(10 + (n.N % 100) AS decimal(18,2)),
           100
    FROM @Layout AS l
    JOIN (SELECT TOP (1000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS N FROM sys.all_objects) AS n
        ON n.N < l.RowCnt
    WHERE @CategoryId IS NULL OR l.CategoryId = @CategoryId;

    SET IDENTITY_INSERT dbo.Products OFF;

    COMMIT TRANSACTION;
END;
GO
