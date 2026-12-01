CREATE TABLE dbo.Customers
(
    Id    int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Customers PRIMARY KEY,
    Name  nvarchar(100)     NOT NULL,
    Email varchar(200)      NOT NULL
);
GO

CREATE TABLE dbo.Products
(
    Id         int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
    Name       nvarchar(100)     NOT NULL,
    CategoryId int               NOT NULL,
    Price      decimal(18,2)     NOT NULL,
    Stock      int               NOT NULL CONSTRAINT CK_Products_Stock CHECK (Stock >= 0)
);
GO

CREATE TABLE dbo.Orders
(
    Id         int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
    CustomerId int               NOT NULL CONSTRAINT FK_Orders_Customers REFERENCES dbo.Customers (Id),
    CreatedAt  datetime2(7)      NOT NULL,
    Status     varchar(20)       NOT NULL
);
GO

CREATE TABLE dbo.OrderItems
(
    Id        int IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderItems PRIMARY KEY,
    OrderId   int               NOT NULL CONSTRAINT FK_OrderItems_Orders REFERENCES dbo.Orders (Id),
    ProductId int               NOT NULL CONSTRAINT FK_OrderItems_Products REFERENCES dbo.Products (Id),
    Quantity  int               NOT NULL,
    UnitPrice decimal(18,2)     NOT NULL
);
GO

-- Profile, seed, counts and checksum of the prepared dataset.
CREATE TABLE dbo.LabMetadata
(
    [Key]   varchar(50)   NOT NULL CONSTRAINT PK_LabMetadata PRIMARY KEY,
    [Value] nvarchar(400) NOT NULL
);
GO
