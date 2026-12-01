CREATE INDEX IX_Products_CategoryId_Id ON dbo.Products (CategoryId, Id) INCLUDE (Name, Price, Stock);
GO

CREATE INDEX IX_Products_Name_Id ON dbo.Products (Name, Id) INCLUDE (CategoryId, Price, Stock);
GO

CREATE INDEX IX_Orders_CustomerId_CreatedAt_Id ON dbo.Orders (CustomerId, CreatedAt, Id);
GO

CREATE INDEX IX_OrderItems_OrderId ON dbo.OrderItems (OrderId, Id) INCLUDE (ProductId, Quantity, UnitPrice);
GO
