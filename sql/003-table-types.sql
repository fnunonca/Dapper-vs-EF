-- Insertable columns of dbo.Products with the same SQL types, for TVP batch inserts.
CREATE TYPE dbo.ProductInsertType AS TABLE
(
    Name       nvarchar(100) NOT NULL,
    CategoryId int           NOT NULL,
    Price      decimal(18,2) NOT NULL,
    Stock      int           NOT NULL
);
GO
