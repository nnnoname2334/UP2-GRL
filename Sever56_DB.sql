-- СЕВЕР 56. В SSMS выполните файл целиком (F5).
-- Подходит для новой базы или для пустой Sever56_DB, созданной вручную.
USE [master];
GO
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
IF DB_ID(N'Sever56_DB') IS NULL
    EXEC(N'CREATE DATABASE [Sever56_DB]');
GO
BEGIN TRY
    IF EXISTS (SELECT 1 FROM [Sever56_DB].sys.tables WHERE is_ms_shipped = 0)
    BEGIN
        PRINT N'В Sever56_DB уже есть таблицы. Установка пропущена, данные сохранены.';
        RETURN;
    END;
    BEGIN TRANSACTION;
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE TABLE [dbo].[CartItems](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[CartId] [int] NOT NULL,
	[ClothingSizeId] [int] NOT NULL,
	[Quantity] [int] NOT NULL,
	[AddedAt] [datetime2](0) NOT NULL,
 CONSTRAINT [PK_CartItems] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE TABLE [dbo].[Carts](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [int] NOT NULL,
	[CreatedAt] [datetime2](0) NOT NULL,
	[UpdatedAt] [datetime2](0) NULL,
 CONSTRAINT [PK_Carts] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE TABLE [dbo].[Categories](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[Name] [nvarchar](100) NOT NULL,
	[Description] [nvarchar](500) NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime2](0) NOT NULL,
 CONSTRAINT [PK_Categories] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE TABLE [dbo].[Clothes](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[Name] [nvarchar](200) NOT NULL,
	[Price] [decimal](18, 2) NOT NULL,
	[Description] [nvarchar](max) NOT NULL,
	[PurchaseCount] [int] NOT NULL,
	[IsAvailable] [bit] NOT NULL,
	[CategoryId] [int] NOT NULL,
	[ImagePath] [nvarchar](500) NULL,
    [Sku] AS (N''SV-'' + CONVERT(nvarchar(12),[Id])) PERSISTED,
	[UnitsPerPack] [int] NOT NULL,
 CONSTRAINT [PK_Clothes] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE TABLE [dbo].[ClothingSizes](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[ClotheId] [int] NOT NULL,
	[LetterSize] [nvarchar](5) NOT NULL,
	[NumericSize] [int] NOT NULL,
	[Quantity] [int] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE TABLE [dbo].[Favorites](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [int] NOT NULL,
	[ClotheId] [int] NOT NULL,
	[CreatedAt] [datetime2](0) NOT NULL,
 CONSTRAINT [PK_Favorites] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE TABLE [dbo].[OrderItems](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[OrderId] [int] NOT NULL,
	[ClothingSizeId] [int] NOT NULL,
	[Quantity] [int] NOT NULL,
	[UnitPrice] [decimal](18, 2) NOT NULL,
	[ProductNameSnapshot] [nvarchar](200) NOT NULL,
	[LetterSizeSnapshot] [nvarchar](5) NOT NULL,
	[NumericSizeSnapshot] [int] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE TABLE [dbo].[Orders](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [int] NOT NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[Status] [nvarchar](30) NOT NULL,
	[TotalPrice] [decimal](18, 2) NOT NULL,
	[DeliveryMethod] [nvarchar](20) NULL,
	[DeliveryAddress] [nvarchar](500) NULL,
	[PickupPointId] [int] NULL,
	[PickupPointNameSnapshot] [nvarchar](150) NULL,
	[PickupPointAddressSnapshot] [nvarchar](500) NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE TABLE [dbo].[PickupPoints](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[Name] [nvarchar](150) NOT NULL,
	[Address] [nvarchar](500) NOT NULL,
	[Phone] [nvarchar](20) NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime2](0) NOT NULL,
 CONSTRAINT [PK_PickupPoints] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE TABLE [dbo].[Reviews](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [int] NOT NULL,
	[ClotheId] [int] NOT NULL,
	[Rating] [tinyint] NOT NULL,
	[Text] [nvarchar](2000) NOT NULL,
	[CreatedAt] [datetime2](0) NOT NULL,
	[UpdatedAt] [datetime2](0) NULL,
 CONSTRAINT [PK_Reviews] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE TABLE [dbo].[Users](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[Login] [nvarchar](50) NOT NULL,
	[PasswordHash] [nvarchar](255) NOT NULL,
	[Phone] [nvarchar](20) NULL,
	[DeliveryAddress] [nvarchar](255) NULL,
	[Role] [nvarchar](20) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[CartItems] ADD  CONSTRAINT [UQ_CartItems_Cart_Size] UNIQUE NONCLUSTERED 
(
	[CartId] ASC,
	[ClothingSizeId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Carts] ADD  CONSTRAINT [UQ_Carts_UserId] UNIQUE NONCLUSTERED 
(
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Categories] ADD  CONSTRAINT [UQ_Categories_Name] UNIQUE NONCLUSTERED 
(
	[Name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE NONCLUSTERED INDEX [IX_Clothes_CategoryId_Price] ON [dbo].[Clothes]
(
	[CategoryId] ASC,
	[Price] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE NONCLUSTERED INDEX [IX_Clothes_Name] ON [dbo].[Clothes]
(
	[Name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[ClothingSizes] ADD  CONSTRAINT [UQ_ClothingSizes_Clothe_Size] UNIQUE NONCLUSTERED 
(
	[ClotheId] ASC,
	[LetterSize] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Favorites] ADD  CONSTRAINT [UQ_Favorites_User_Clothe] UNIQUE NONCLUSTERED 
(
	[UserId] ASC,
	[ClotheId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE NONCLUSTERED INDEX [IX_OrderItems_OrderId] ON [dbo].[OrderItems]
(
	[OrderId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE NONCLUSTERED INDEX [IX_Orders_UserId_CreatedAt] ON [dbo].[Orders]
(
	[UserId] ASC,
	[CreatedAt] DESC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE NONCLUSTERED INDEX [IX_PickupPoints_IsActive] ON [dbo].[PickupPoints]
(
	[IsActive] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Reviews] ADD  CONSTRAINT [UQ_Reviews_User_Clothe] UNIQUE NONCLUSTERED 
(
	[UserId] ASC,
	[ClotheId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'CREATE NONCLUSTERED INDEX [IX_Reviews_ClotheId] ON [dbo].[Reviews]
(
	[ClotheId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Users] ADD UNIQUE NONCLUSTERED 
(
	[Login] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[CartItems] ADD  CONSTRAINT [DF_CartItems_AddedAt]  DEFAULT (sysutcdatetime()) FOR [AddedAt]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Carts] ADD  CONSTRAINT [DF_Carts_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Categories] ADD  CONSTRAINT [DF_Categories_IsActive]  DEFAULT ((1)) FOR [IsActive]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Categories] ADD  CONSTRAINT [DF_Categories_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Clothes] ADD  CONSTRAINT [DF_Clothes_UnitsPerPack]  DEFAULT ((1)) FOR [UnitsPerPack]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[ClothingSizes] ADD  DEFAULT ((0)) FOR [Quantity]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Favorites] ADD  CONSTRAINT [DF_Favorites_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Orders] ADD  DEFAULT (getdate()) FOR [CreatedAt]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Orders] ADD  DEFAULT (''Placed'') FOR [Status]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Orders] ADD  CONSTRAINT [DF_Orders_TotalPrice]  DEFAULT ((0)) FOR [TotalPrice]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[PickupPoints] ADD  CONSTRAINT [DF_PickupPoints_IsActive]  DEFAULT ((1)) FOR [IsActive]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[PickupPoints] ADD  CONSTRAINT [DF_PickupPoints_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Reviews] ADD  CONSTRAINT [DF_Reviews_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Users] ADD  DEFAULT (''User'') FOR [Role]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[CartItems]  WITH CHECK ADD  CONSTRAINT [FK_CartItems_Carts] FOREIGN KEY([CartId])
REFERENCES [dbo].[Carts] ([Id])
ON DELETE CASCADE';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[CartItems] CHECK CONSTRAINT [FK_CartItems_Carts]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[CartItems]  WITH CHECK ADD  CONSTRAINT [FK_CartItems_ClothingSizes] FOREIGN KEY([ClothingSizeId])
REFERENCES [dbo].[ClothingSizes] ([Id])';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[CartItems] CHECK CONSTRAINT [FK_CartItems_ClothingSizes]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Carts]  WITH CHECK ADD  CONSTRAINT [FK_Carts_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([Id])
ON DELETE CASCADE';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Carts] CHECK CONSTRAINT [FK_Carts_Users]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Clothes]  WITH CHECK ADD  CONSTRAINT [FK_Clothes_Categories] FOREIGN KEY([CategoryId])
REFERENCES [dbo].[Categories] ([Id])';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Clothes] CHECK CONSTRAINT [FK_Clothes_Categories]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[ClothingSizes]  WITH CHECK ADD  CONSTRAINT [FK_ClothingSizes_Clothes] FOREIGN KEY([ClotheId])
REFERENCES [dbo].[Clothes] ([Id])';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[ClothingSizes] CHECK CONSTRAINT [FK_ClothingSizes_Clothes]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Favorites]  WITH CHECK ADD  CONSTRAINT [FK_Favorites_Clothes] FOREIGN KEY([ClotheId])
REFERENCES [dbo].[Clothes] ([Id])';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Favorites] CHECK CONSTRAINT [FK_Favorites_Clothes]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Favorites]  WITH CHECK ADD  CONSTRAINT [FK_Favorites_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([Id])
ON DELETE CASCADE';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Favorites] CHECK CONSTRAINT [FK_Favorites_Users]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[OrderItems]  WITH CHECK ADD  CONSTRAINT [FK_OrderItems_ClothingSizes] FOREIGN KEY([ClothingSizeId])
REFERENCES [dbo].[ClothingSizes] ([Id])';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[OrderItems] CHECK CONSTRAINT [FK_OrderItems_ClothingSizes]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[OrderItems]  WITH CHECK ADD  CONSTRAINT [FK_OrderItems_Orders] FOREIGN KEY([OrderId])
REFERENCES [dbo].[Orders] ([Id])';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[OrderItems] CHECK CONSTRAINT [FK_OrderItems_Orders]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Orders]  WITH CHECK ADD  CONSTRAINT [FK_Orders_PickupPoints] FOREIGN KEY([PickupPointId])
REFERENCES [dbo].[PickupPoints] ([Id])';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT [FK_Orders_PickupPoints]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Orders]  WITH CHECK ADD  CONSTRAINT [FK_Orders_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([Id])';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT [FK_Orders_Users]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Reviews]  WITH CHECK ADD  CONSTRAINT [FK_Reviews_Clothes] FOREIGN KEY([ClotheId])
REFERENCES [dbo].[Clothes] ([Id])';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Reviews] CHECK CONSTRAINT [FK_Reviews_Clothes]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Reviews]  WITH CHECK ADD  CONSTRAINT [FK_Reviews_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([Id])';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Reviews] CHECK CONSTRAINT [FK_Reviews_Users]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[CartItems]  WITH CHECK ADD  CONSTRAINT [CK_CartItems_Quantity] CHECK  (([Quantity]>(0)))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[CartItems] CHECK CONSTRAINT [CK_CartItems_Quantity]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Categories]  WITH CHECK ADD  CONSTRAINT [CK_Categories_Name_NotEmpty] CHECK  ((len(ltrim(rtrim([Name])))>(0)))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Categories] CHECK CONSTRAINT [CK_Categories_Name_NotEmpty]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Clothes]  WITH CHECK ADD  CONSTRAINT [CK_Clothes_Price] CHECK  (([Price]>=(0)))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Clothes] CHECK CONSTRAINT [CK_Clothes_Price]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Clothes]  WITH CHECK ADD  CONSTRAINT [CK_Clothes_PurchaseCount] CHECK  (([PurchaseCount]>=(0)))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Clothes] CHECK CONSTRAINT [CK_Clothes_PurchaseCount]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Clothes]  WITH CHECK ADD  CONSTRAINT [CK_Clothes_UnitsPerPack] CHECK  (([UnitsPerPack]>=(1)))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Clothes] CHECK CONSTRAINT [CK_Clothes_UnitsPerPack]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[ClothingSizes]  WITH CHECK ADD  CONSTRAINT [CK_ClothingSizes_Quantity] CHECK  (([Quantity]>=(0)))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[ClothingSizes] CHECK CONSTRAINT [CK_ClothingSizes_Quantity]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[OrderItems]  WITH CHECK ADD  CONSTRAINT [CK_OrderItems_Quantity] CHECK  (([Quantity]>(0)))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[OrderItems] CHECK CONSTRAINT [CK_OrderItems_Quantity]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[OrderItems]  WITH CHECK ADD  CONSTRAINT [CK_OrderItems_UnitPrice] CHECK  (([UnitPrice]>=(0)))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[OrderItems] CHECK CONSTRAINT [CK_OrderItems_UnitPrice]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Orders]  WITH CHECK ADD  CONSTRAINT [CK_Orders_DeliveryData] CHECK  (([DeliveryMethod] IS NULL AND [PickupPointId] IS NULL AND [DeliveryAddress] IS NULL OR [DeliveryMethod]=N''Delivery'' AND [PickupPointId] IS NULL AND [DeliveryAddress] IS NOT NULL AND len(ltrim(rtrim([DeliveryAddress])))>(0) OR [DeliveryMethod]=N''Pickup'' AND [PickupPointId] IS NOT NULL AND [DeliveryAddress] IS NULL))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT [CK_Orders_DeliveryData]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Orders]  WITH CHECK ADD  CONSTRAINT [CK_Orders_Status] CHECK  (([Status]=N''Cancelled'' OR [Status]=N''Received'' OR [Status]=N''ReadyForPickup'' OR [Status]=N''Shipped'' OR [Status]=N''Processing'' OR [Status]=N''Placed''))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT [CK_Orders_Status]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Orders]  WITH CHECK ADD  CONSTRAINT [CK_Orders_TotalPrice] CHECK  (([TotalPrice]>=(0)))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT [CK_Orders_TotalPrice]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[PickupPoints]  WITH CHECK ADD  CONSTRAINT [CK_PickupPoints_Address_NotEmpty] CHECK  ((len(ltrim(rtrim([Address])))>(0)))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[PickupPoints] CHECK CONSTRAINT [CK_PickupPoints_Address_NotEmpty]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[PickupPoints]  WITH CHECK ADD  CONSTRAINT [CK_PickupPoints_Name_NotEmpty] CHECK  ((len(ltrim(rtrim([Name])))>(0)))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[PickupPoints] CHECK CONSTRAINT [CK_PickupPoints_Name_NotEmpty]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Reviews]  WITH CHECK ADD  CONSTRAINT [CK_Reviews_Rating] CHECK  (([Rating]>=(1) AND [Rating]<=(5)))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Reviews] CHECK CONSTRAINT [CK_Reviews_Rating]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Reviews]  WITH CHECK ADD  CONSTRAINT [CK_Reviews_Text_NotEmpty] CHECK  ((len(ltrim(rtrim([Text])))>(0)))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Reviews] CHECK CONSTRAINT [CK_Reviews_Text_NotEmpty]';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Users]  WITH CHECK ADD  CONSTRAINT [CK_Users_Role] CHECK  (([Role]=N''Admin'' OR [Role]=N''User''))';
    EXEC [Sever56_DB].sys.sp_executesql N'ALTER TABLE [dbo].[Users] CHECK CONSTRAINT [CK_Users_Role]';
    EXEC [Sever56_DB].sys.sp_executesql N'INSERT dbo.Categories (Name, Description) VALUES
(N''Худи'',N''Тёплые модели с капюшоном''),(N''Лонгсливы'',N''Длинный рукав''),
(N''Футболки'',N''Базовый слой''),(N''Рубашки'',N''Городская коллекция'')';
    EXEC [Sever56_DB].sys.sp_executesql N'INSERT dbo.Clothes (Name,Price,Description,PurchaseCount,IsAvailable,CategoryId) VALUES
(N''Футболка «Маяк»'',1590,N''Молочный хлопок, прямой крой и плотная горловина.'',0,1,3),
(N''Худи «Канал»'',4290,N''Глубокий синий цвет, мягкий футер и карман кенгуру.'',0,1,1),
(N''Футболка «Графит»'',1790,N''Тёмно-серый трикотаж свободного кроя.'',0,1,3),
(N''Рубашка «Роща»'',3490,N''Зелёный хлопковый твил с накладным карманом.'',0,1,4),
(N''Лонгслив «Туман»'',2390,N''Серо-голубой хлопок с эластичными манжетами.'',0,1,2),
(N''Худи «Закат»'',4590,N''Терракотовый футер с начёсом и двойным капюшоном.'',0,1,1),
(N''Рубашка «Берег»'',3690,N''Песочный лён для тёплой погоды.'',0,1,4),
(N''Лонгслив «Хвоя»'',2490,N''Тёмно-зелёный трикотаж, чуть спущенное плечо.'',0,1,2)';
    EXEC [Sever56_DB].sys.sp_executesql N'INSERT dbo.ClothingSizes (ClotheId,LetterSize,NumericSize,Quantity)
SELECT c.Id, v.LetterSize, v.NumericSize, (c.Id*3+v.NumericSize)%9+1
FROM dbo.Clothes c CROSS JOIN (VALUES (''S'',44),(''M'',46),(''L'',48),(''XL'',50)) v(LetterSize,NumericSize)';
    EXEC [Sever56_DB].sys.sp_executesql N'INSERT dbo.PickupPoints (Name,Address) VALUES
(N''Север 56 · Центр'',N''Долгопрудный, Первомайская ул., 5''),
(N''Север 56 · Кампус'',N''Долгопрудный, Институтский пер., 9''),
(N''Север 56 · Набережная'',N''Долгопрудный, Набережная ул., 1'')';

    EXEC [Sever56_DB].sys.sp_executesql N'
        SELECT DB_NAME() AS [База],
            (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0) AS [Таблицы],
            (SELECT COUNT(Sku) FROM dbo.Clothes) AS [Товары],
            (SELECT COUNT(*) FROM dbo.ClothingSizes) AS [Размерные позиции],
            (SELECT COUNT(*) FROM dbo.PickupPoints) AS [Пункты выдачи];';
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
