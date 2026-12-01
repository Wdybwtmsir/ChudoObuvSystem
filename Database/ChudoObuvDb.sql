-- Скрипт создания и заполнения базы данных «Чудо Обувь» (MS SQL Server, 3НФ)
-- Единый стиль именования: PascalCase, явное именование всех ограничений

IF DB_ID(N'ChudoObuvDb') IS NOT NULL
BEGIN
    ALTER DATABASE ChudoObuvDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE ChudoObuvDb;
END;
GO

CREATE DATABASE ChudoObuvDb;
GO

USE ChudoObuvDb;
GO

-- 1. Справочник ролей пользователей
CREATE TABLE dbo.Roles (
    RoleId INT IDENTITY(1, 1) NOT NULL,
    RoleName NVARCHAR(50) NOT NULL,
    CONSTRAINT PK_Roles PRIMARY KEY (RoleId),
    CONSTRAINT UQ_Roles_RoleName UNIQUE (RoleName)
);
GO

-- 2. Пользователи системы (вход только по логину, без пароля)
CREATE TABLE dbo.Users (
    UserId INT IDENTITY(1, 1) NOT NULL,
    LastName NVARCHAR(100) NOT NULL,
    FirstName NVARCHAR(100) NOT NULL,
    MiddleName NVARCHAR(100) NULL,
    Login NVARCHAR(100) NOT NULL,
    RoleId INT NOT NULL,
    CONSTRAINT PK_Users PRIMARY KEY (UserId),
    CONSTRAINT UQ_Users_Login UNIQUE (Login),
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId)
        REFERENCES dbo.Roles (RoleId)
        ON UPDATE CASCADE
        ON DELETE NO ACTION
);
GO

-- 3. Категории обуви
CREATE TABLE dbo.Categories (
    CategoryId INT IDENTITY(1, 1) NOT NULL,
    CategoryName NVARCHAR(100) NOT NULL,
    CONSTRAINT PK_Categories PRIMARY KEY (CategoryId),
    CONSTRAINT UQ_Categories_CategoryName UNIQUE (CategoryName)
);
GO

-- 4. Подкатегории обуви
CREATE TABLE dbo.Subcategories (
    SubcategoryId INT IDENTITY(1, 1) NOT NULL,
    SubcategoryName NVARCHAR(100) NOT NULL,
    CONSTRAINT PK_Subcategories PRIMARY KEY (SubcategoryId),
    CONSTRAINT UQ_Subcategories_SubcategoryName UNIQUE (SubcategoryName)
);
GO

-- 5. Производители обуви
CREATE TABLE dbo.Manufacturers (
    ManufacturerId INT IDENTITY(1, 1) NOT NULL,
    ManufacturerName NVARCHAR(150) NOT NULL,
    CONSTRAINT PK_Manufacturers PRIMARY KEY (ManufacturerId),
    CONSTRAINT UQ_Manufacturers_ManufacturerName UNIQUE (ManufacturerName)
);
GO

-- 6. Модели обуви (каталог товаров)
CREATE TABLE dbo.Products (
    ProductId INT IDENTITY(1, 1) NOT NULL,
    CategoryId INT NOT NULL,
    SubcategoryId INT NOT NULL,
    ManufacturerId INT NOT NULL,
    ProductName NVARCHAR(255) NOT NULL,
    ImageFileName NVARCHAR(255) NULL,
    Description NVARCHAR(MAX) NULL,
    Composition NVARCHAR(MAX) NULL,
    BasePrice DECIMAL(10, 2) NOT NULL,
    CONSTRAINT PK_Products PRIMARY KEY (ProductId),
    CONSTRAINT UQ_Products_ProductName_ManufacturerId UNIQUE (ProductName, ManufacturerId),
    CONSTRAINT CK_Products_BasePrice CHECK (BasePrice >= 0),
    CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryId)
        REFERENCES dbo.Categories (CategoryId)
        ON UPDATE CASCADE
        ON DELETE NO ACTION,
    CONSTRAINT FK_Products_Subcategories FOREIGN KEY (SubcategoryId)
        REFERENCES dbo.Subcategories (SubcategoryId)
        ON UPDATE CASCADE
        ON DELETE NO ACTION,
    CONSTRAINT FK_Products_Manufacturers FOREIGN KEY (ManufacturerId)
        REFERENCES dbo.Manufacturers (ManufacturerId)
        ON UPDATE CASCADE
        ON DELETE NO ACTION
);
GO

-- 7. Размерная сетка
CREATE TABLE dbo.Sizes (
    SizeId INT IDENTITY(1, 1) NOT NULL,
    SizeValue DECIMAL(4, 1) NOT NULL,
    CONSTRAINT PK_Sizes PRIMARY KEY (SizeId),
    CONSTRAINT UQ_Sizes_SizeValue UNIQUE (SizeValue),
    CONSTRAINT CK_Sizes_SizeValue CHECK (SizeValue > 0)
);
GO

-- 8. Товарные позиции на складе (модель + размер + доступный остаток)
CREATE TABLE dbo.StockItems (
    StockItemId INT IDENTITY(1, 1) NOT NULL,
    ProductId INT NOT NULL,
    SizeId INT NOT NULL,
    AvailableQuantity INT NOT NULL CONSTRAINT DF_StockItems_AvailableQuantity DEFAULT (0),
    CONSTRAINT PK_StockItems PRIMARY KEY (StockItemId),
    CONSTRAINT UQ_StockItems_ProductId_SizeId UNIQUE (ProductId, SizeId),
    CONSTRAINT CK_StockItems_AvailableQuantity CHECK (AvailableQuantity >= 0),
    CONSTRAINT FK_StockItems_Products FOREIGN KEY (ProductId)
        REFERENCES dbo.Products (ProductId)
        ON UPDATE CASCADE
        ON DELETE CASCADE,
    CONSTRAINT FK_StockItems_Sizes FOREIGN KEY (SizeId)
        REFERENCES dbo.Sizes (SizeId)
        ON UPDATE CASCADE
        ON DELETE NO ACTION
);
GO

-- 9. Заказы (шапка заказа)
CREATE TABLE dbo.Orders (
    OrderId INT IDENTITY(1, 1) NOT NULL,
    OrderNumber INT NOT NULL,
    OrderDate DATE NOT NULL,
    UserId INT NOT NULL,
    CONSTRAINT PK_Orders PRIMARY KEY (OrderId),
    CONSTRAINT UQ_Orders_OrderNumber UNIQUE (OrderNumber),
    CONSTRAINT FK_Orders_Users FOREIGN KEY (UserId)
        REFERENCES dbo.Users (UserId)
        ON UPDATE CASCADE
        ON DELETE NO ACTION
);
GO

-- 10. Состав заказов (строки заказа)
CREATE TABLE dbo.OrderItems (
    OrderItemId INT IDENTITY(1, 1) NOT NULL,
    OrderId INT NOT NULL,
    StockItemId INT NOT NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(10, 2) NOT NULL,
    CONSTRAINT PK_OrderItems PRIMARY KEY (OrderItemId),
    CONSTRAINT UQ_OrderItems_OrderId_StockItemId UNIQUE (OrderId, StockItemId),
    CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0),
    CONSTRAINT CK_OrderItems_UnitPrice CHECK (UnitPrice >= 0),
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId)
        REFERENCES dbo.Orders (OrderId)
        ON UPDATE CASCADE
        ON DELETE CASCADE,
    CONSTRAINT FK_OrderItems_StockItems FOREIGN KEY (StockItemId)
        REFERENCES dbo.StockItems (StockItemId)
        ON UPDATE CASCADE
        ON DELETE NO ACTION
);
GO

-- Представление для получения сводной информации и итоговых сумм по заказам
CREATE VIEW dbo.OrderTotalsView AS
SELECT
    o.OrderId,
    o.OrderNumber,
    o.OrderDate,
    o.UserId,
    LTRIM(RTRIM(CONCAT(u.LastName, N' ', u.FirstName, N' ', ISNULL(u.MiddleName, N'')))) AS CustomerFullName,
    COALESCE(SUM(oi.Quantity * oi.UnitPrice), 0) AS TotalAmount
FROM dbo.Orders AS o
INNER JOIN dbo.Users AS u ON u.UserId = o.UserId
LEFT JOIN dbo.OrderItems AS oi ON oi.OrderId = o.OrderId
GROUP BY o.OrderId, o.OrderNumber, o.OrderDate, o.UserId, u.LastName, u.FirstName, u.MiddleName;
GO

-- Заполнение справочника ролей
SET IDENTITY_INSERT dbo.Roles ON;
INSERT INTO dbo.Roles (RoleId, RoleName) VALUES
    (1, N'Авторизованный пользователь'),
    (2, N'Менеджер'),
    (3, N'Администратор');
SET IDENTITY_INSERT dbo.Roles OFF;
GO

-- Заполнение пользователей
SET IDENTITY_INSERT dbo.Users ON;
INSERT INTO dbo.Users (UserId, LastName, FirstName, MiddleName, Login, RoleId) VALUES
    (1, N'Иванов', N'Иван', N'Сергеевич', N'isivanov', 3),
    (2, N'Петров', N'Пётр', N'Алексеевич', N'papetrov', 2),
    (3, N'Сидорова', N'Анна', N'Дмитриевна', N'asidorova', 1),
    (4, N'Кузнецова', N'Екатерина', N'Андреевна', N'ekuznetsova', 2),
    (5, N'Смирнов', N'Дмитрий', N'Владимирович', N'dsmirnov', 1),
    (6, N'Попов', N'Алексей', N'Николаевич', N'apopov', 3),
    (7, N'Васильева', N'Ольга', N'Игоревна', N'ovasileva', 1),
    (8, N'Соколов', N'Павел', N'Викторович', N'psokolov', 2),
    (9, N'Михайлова', N'Татьяна', N'Юрьевна', N'tmikhailova', 1),
    (10, N'Новикова', N'Наталья', N'Сергеевна', N'nnovikova', 2),
    (11, N'Фёдоров', N'Андрей', N'Максимович', N'afedorov', 3),
    (12, N'Морозов', N'Сергей', N'Павлович', N'smorozov', 1),
    (13, N'Волкова', N'Юлия', N'Александровна', N'jvolkova', 2),
    (14, N'Алексеев', N'Артём', N'Евгеньевич', N'aalekseev', 1),
    (15, N'Лебедева', N'Ирина', N'Владимировна', N'ilebedeva', 1),
    (16, N'Егоров', N'Никита', N'Денисович', N'negorov', 2),
    (17, N'Павлова', N'Елена', N'Петровна', N'epavlova', 1),
    (18, N'Козлов', N'Роман', N'Олегович', N'rkozlov', 3),
    (19, N'Степанова', N'Виктория', N'Романовна', N'vstepanova', 2),
    (20, N'Николаев', N'Владимир', N'Иванович', N'vnikolaev', 1);
SET IDENTITY_INSERT dbo.Users OFF;
GO

-- Заполнение категорий
SET IDENTITY_INSERT dbo.Categories ON;
INSERT INTO dbo.Categories (CategoryId, CategoryName) VALUES
    (1, N'Детская обувь'),
    (2, N'Женская обувь'),
    (3, N'Мужская обувь');
SET IDENTITY_INSERT dbo.Categories OFF;
GO

-- Заполнение подкатегорий
SET IDENTITY_INSERT dbo.Subcategories ON;
INSERT INTO dbo.Subcategories (SubcategoryId, SubcategoryName) VALUES
    (1, N'Кроссовки'),
    (2, N'Сапоги'),
    (3, N'Босоножки'),
    (4, N'Туфли'),
    (5, N'Ботинки');
SET IDENTITY_INSERT dbo.Subcategories OFF;
GO

-- Заполнение производителей
SET IDENTITY_INSERT dbo.Manufacturers ON;
INSERT INTO dbo.Manufacturers (ManufacturerId, ManufacturerName) VALUES
    (1, N'Малыш-Спорт'),
    (2, N'Топ-Топ'),
    (3, N'Лапушка'),
    (4, N'Тёплые ножки'),
    (5, N'Северята'),
    (6, N'Весна'),
    (7, N'Здоровый шаг'),
    (8, N'Карапуз'),
    (9, N'Маленький франт'),
    (10, N'Барбари'),
    (11, N'Твой комфорт'),
    (12, N'Стиль и комфорт'),
    (13, N'Кожевенные традиции'),
    (14, N'Модный силуэт'),
    (15, N'Азимут'),
    (16, N'Берестов');
SET IDENTITY_INSERT dbo.Manufacturers OFF;
GO

-- Заполнение моделей обуви
SET IDENTITY_INSERT dbo.Products ON;
INSERT INTO dbo.Products (ProductId, CategoryId, SubcategoryId, ManufacturerId, ProductName, ImageFileName, Description, Composition, BasePrice) VALUES
    (1, 1, 1, 1, N'Кроссовки детские «Звёздочка» экокожа', N'IMG_KS_195217.png', N'Кроссовки детские «Звёздочка» экокожа. Производитель: ООО «Малыш-Спорт», г. Смоленск', N'Верх — экокожа (полиуретан на хлопковой основе), подкладка — хлопок 100%, подошва — ПВХ', 2190.00),
    (2, 1, 1, 2, N'Кроссовки детские «Гонщик» экокожа', N'IMG_KS_195213.png', N'Кроссовки детские «Гонщик» экокожа. Производитель: Фабрика «Топ-Топ», г. Киров', N'Верх — экокожа (микрофибра), подкладка — текстиль сетчатый (полиэстер), подошва — термопластичная резина (ТЭП)', 2490.00),
    (3, 1, 1, 3, N'Кроссовки детские «Радуга» экокожа перфорированная', N'IMG_KS_195222.png', N'Кроссовки детские «Радуга» экокожа перфорированная. Производитель: ИП Смирнова Л.В. (бренд «Лапушка»), г. Вологда', N'Верх — экокожа перфорированная, вставки — нейлон, стелька — ортопедическая с латексной подушкой, подошва — ЭВА', 1990.00),
    (4, 1, 2, 4, N'Сапожки детские «Снежинка» зимние на меху', N'IMG_KB_185501.png', N'Сапожки детские «Снежинка» зимние на меху. Производитель: ООО «Тёплые ножки», г. Новосибирск', N'Верх — экокожа морозостойкая, утеплитель — искусственный мех (акрил 70%, полиэстер 30%), подкладка — флис, подошва — термоэластопласт (ТЭП)', 3490.00),
    (5, 1, 2, 5, N'Сапожки детские «Медвежонок» демисезонные непромокаемые', N'IMG_KB_164816.png', N'Сапожки детские «Медвежонок» демисезонные непромокаемые. Производитель: Компания «Северята», г. Архангельск', N'Верх — плащёвая ткань с водоотталкивающей пропиткой (полиэстер 100%), отделка — экокожа, подкладка — микрофибра, мембрана — AirTex, подошва — резина', 3190.00),
    (6, 1, 2, 6, N'Сапожки детские «Принцесса» кожаные', N'IMG_KB_164811.png', N'Сапожки детские «Принцесса» кожаные. Производитель: Мастерская «Весна», г. Тула', N'Верх — натуральная кожа (КРС), подкладка — шерсть натуральная (70%), байка (30%), стелька — войлочная, подошва — полиуретан', 4290.00),
    (7, 1, 3, 7, N'Сандалии детские «Пчёлка» ортопедические летние', N'IMG_KSd_195207.png', N'Сандалии детские «Пчёлка» ортопедические летние. Производитель: ООО «Здоровый шаг», г. Воронеж', N'Верх — нубук натуральный, подкладка — кожа растительного дубления, стелька — анатомическая с супинатором (латекс + пробка), подошва — каучук', 2790.00),
    (8, 1, 3, 8, N'Сандалии детские «Морячок» текстильные с фиксатором', N'IMG_KSd_185508.png', N'Сандалии детские «Морячок» текстильные с фиксатором. Производитель: ИП Кузнецов А.Д. (бренд «Карапуз»), г. Краснодар', N'Верх — джинсовая ткань (хлопок 100%), окантовка — искусственная кожа, подкладка — хлопок, подошва — ЭВА лёгкая', 1690.00),
    (9, 1, 4, 9, N'Туфли детские «Бантик» лаковые праздничные', N'IMG_KSho_185512.png', N'Туфли детские «Бантик» лаковые праздничные. Производитель: Дом обуви «Маленький франт», г. Москва', N'Верх — искусственная лаковая кожа (ПВХ), носок усиленный — термопластичный полиуретан, подкладка — кожа искусственная дышащая, стелька — анатомическая с амортизацией, подошва — полиуретан', 2390.00),
    (10, 2, 2, 10, N'Сапоги зимние натуральная кожа', N'IMG_WB_170905.png', N'Сапоги женские зимние, нескользящая, устойчивая подошва, натуральный мех. Производитель: Дом обуви «Барбари», г. Новороссийск', N'Верх — натуральная кожа, подкладка — евромех, натуральный мех, текстильный утеплитель, подошва — резина', 25000.00),
    (11, 2, 2, 10, N'Сапоги осенние натуральная кожа', N'IMG_WB_170859.png', N'Сапоги женские демисезонные из высококачественной натуральной кожи. Производитель: Дом обуви «Барбари», г. Новороссийск', N'Верх — натуральная кожа, подкладка — текстильный утеплитель, стелька — текстиль, подошва — ТПР', 15000.00),
    (12, 2, 2, 11, N'Сапоги трубы демисезонные замшевые', N'IMG_WB_170906.png', N'Сапоги женские демисезонные замшевые. Производитель: ОАО «Твой комфорт», г. Ярославль', N'Верх — натуральная замша, утепленные, тракторная подошва, стелька — байка, подошва — резина', 17000.00),
    (13, 2, 3, 12, N'Босоножки «Песчаный берег» коричневые', N'IMG_WSd_174332.png', N'Коричневая кожаная модель с открытым носком, боковой пряжкой и закрытым каблуком. Производитель: ИП «Стиль и комфорт», г. Санкт-Петербург', N'Верх — 100% козья кожа, подкладка — 100% кожа; подошва: 100% кожа', 7500.00),
    (14, 2, 3, 13, N'Женские босоножки «Черный кофе» со скульптурным каблуком', N'IMG_WSd_185156.png', N'Открытый носок и ремешок со сборной пряжкой, низкий каблук и резиновая подошва гарантируют комфорт. Производитель: ЗАО «Кожевенные традиции», г. Вятка', N'Верх — кожа собственного производств, подкладка — кожа; подошва: резина', 5600.00),
    (15, 2, 3, 14, N'Босоножки женские «Летний бриз»', N'IMG_WSd_185551.png', N'Босоножки женские кожаные белые, регулируемый ремешок, закрытый каблук и кожаная подошва. Производитель: ООО «Модный силуэт», г. Кострома', N'Верх — натуральная кожа, подкладка — натуральная кожа, подошва — кожа', 7130.00),
    (16, 2, 4, 14, N'Демисезонные туфли натуральная кожа', N'IMG_WSho_174409.png', N'Комфортные лаконичные лодочки, классический дизайна с современными акцентами. Производитель: ООО «Модный силуэт», г. Кострома', N'Верх — натуральная овечья кожа, подкладка и стелька — натуральная овечья кожа, подошва — резина', 12340.00),
    (17, 2, 4, 13, N'Туфли женские натуральная кожа с металлическими вставками', N'IMG_WSho_185202.png', N'Стильные туфли для весеннего и летнего сезона. Производитель: ЗАО «Кожевенные традиции», г. Вятка', N'Верх — натуральная телячьей кожа, металлическая пряжка, подкладка и стелька— натуральная овечья кожа, подошва — резина', 7757.00),
    (18, 2, 4, 12, N'Туфли классические лодочки натуральная кожа', N'IMG_WSho_185545.png', N'Модель из натуральной кожи, классический острый носок и изящная шпилька. Производитель: ИП «Стиль и комфорт», г. Санкт-Петербург', N'Верх — натуральная кожа, подкладка и стелька — натуральная кожа, подошва — тунит', 7550.00),
    (19, 2, 1, 2, N'Кроссовки белые с оранжевым и красным', N'IMG_WS_174110.png', N'Многослойный верх из кожи и текстиля. Производитель: Фабрика «Топ-Топ», г. Киров', N'Верх — 70% кожа, 30% текстиль, подкладка — текстиль, подошва — резина', 9450.00),
    (20, 2, 1, 2, N'Кроссовки летние кожаные', N'IMG_WS_185528.png', N'Уверенность на каждом шагу. Материал обеспечивает долговечность и комфорт при носке. Производитель: Фабрика «Топ-Топ», г. Киров', N'Верх — 87% кожа, 11% текстиль, 2% синтетика; подкладка: 100% текстиль; подошва: резина, пластик', 8565.00),
    (21, 2, 1, 12, N'Кроссовки кожаные', N'IMG_WS_185535.png', N'Кроссовки женские из натуральной кожи. Производитель: ИП «Стиль и комфорт», г. Санкт-Петербург', N'Верх — натуральная кожа, подкладка — кожа, подошва — полиуретан', 8765.00),
    (22, 2, 1, 12, N'Кроссовки «Стиль и комфорт»', N'IMG_WS_185538.png', N'Кроссовки женские из натуральной кожи и синтетических материалов, сетчатые вставки. Производитель: ИП «Стиль и комфорт», г. Санкт-Петербург', N'Верх — 70% кожа, 20% полиамид, 10% полиуретан; подкладка — текстиль, подошва — ТПУ', 7795.00),
    (23, 3, 1, 15, N'Кроссовки для бега «Драйв»', N'IMG_MS_185531.png', N'Сочетание стиля, комфорта и современных технологий. Производитель: Фабрика «Азимут», г. Санкт-Петербург', N'Верх — сетка, подкладка — текстиль, подошва — резина', 6550.00),
    (24, 3, 1, 15, N'Кроссовки «Азимут Бег»', N'IMG_MS_185532.png', N'Универсальный выбор для повседневного использования. Производитель: Фабрика «Азимут», г. Санкт-Петербург', N'Верх — 6% кожа, 29% текстиль, 15% полимерные материалы; подкладка — 100% текстиль; подошва — полимерные материалы, резина', 7890.00),
    (25, 3, 1, 2, N'Кроссовки', N'IMG_MS_185533.png', N'Кроссовки для мужчин, идеальное сочетание стиля и комфорта. Производитель: Фабрика «Топ-Топ», г. Киров', N'Верх — 56% кожа, 29% текстиль, 15% полимерные материалы; подкладка — 100% текстиль; подошва — полимерные материалы, резина', 9567.00),
    (26, 3, 4, 10, N'Черные туфли в классическом стиле — база для деловых образов', N'IMG_MSho_190514.png', N'Модель выполнена из натуральной кожи, на резиновой подошве. Производитель: Дом обуви «Барбари», г. Новороссийск', N'Верх — натуральная кожа, подкладка — текстиль, стелька — натуральная кожа, подошва — резина', 24569.00),
    (27, 3, 4, 16, N'Туфли мужские светлые классика демисезонные', N'IMG_MSho_190518.png', N'Туфли на низком каблуке кожаные', N'Верх — натуральная кожа, подкладка — текстиль, стелька — натуральная кожа, подошва — ТЭП', 10155.00),
    (28, 3, 4, 16, N'Туфли из натуральной кожи', N'IMG_MSho_191612.png', N'Модель выполнена из натуральной кожи, на резиновой подошве, поддеживает классический и деловой стиль образов. Производитель: Дом обуви «Берестов», г. Москва', N'Верх — натуральная кожа, подкладка — натуральная кожа, стелька — натуральная кожа, подошва — резина', 25625.00),
    (29, 3, 5, 10, N'Ботинки мужские демисезонные', N'IMG_MB_174349.png', N'Ботинки из натуральной кожи темно-коричневого и черного цвета на шнурках. Производитель: Дом обуви «Берестов», г. Москва', N'Верх — натуральная кожа, подкладка — текстиль, подошва — искусственный материал', 21500.00),
    (30, 3, 5, 13, N'Ботинки черные из натуральной кожи', N'IMG_MB_191200.png', N'Ботинки представляют баланс традиций и современности. Выполнены из натуральной кожи насыщенного черного цвета. Производитель: ЗАО «Кожевенные традиции», г. Вятка', N'Верх — натуральная кожа, подкладка — ворсин, стелька — ворсин, подошва — тунит', 14567.00),
    (31, 3, 5, 10, N'Ботинки зимние классические', N'IMG_MB_191205.png', N'Выбор на каждый день — натуральная кожа, натуральный мех. Производитель: Дом обуви «Барбари», г. Новороссийск', N'Верх — натуральная кожа, подкладка — натуральный мех, стелька — натуральный мех, подошва — ТЭП', 15670.00);
SET IDENTITY_INSERT dbo.Products OFF;
GO

-- Заполнение размерной сетки
SET IDENTITY_INSERT dbo.Sizes ON;
INSERT INTO dbo.Sizes (SizeId, SizeValue) VALUES
    (1, 18.0), (2, 19.0), (3, 20.0), (4, 21.0), (5, 22.0),
    (6, 23.0), (7, 24.0), (8, 25.0), (9, 26.0), (10, 27.0),
    (11, 28.0), (12, 29.0), (13, 30.0), (14, 31.0), (15, 32.0),
    (16, 33.0), (17, 34.0), (18, 35.0), (19, 36.0), (20, 36.5),
    (21, 37.0), (22, 37.5), (23, 38.0), (24, 38.5), (25, 39.0),
    (26, 39.5), (27, 40.0), (28, 40.5), (29, 41.0), (30, 41.5),
    (31, 42.0), (32, 42.5), (33, 43.0), (34, 44.0), (35, 45.0);
SET IDENTITY_INSERT dbo.Sizes OFF;
GO

-- Заполнение остатков по товарным позициям
SET IDENTITY_INSERT dbo.StockItems ON;
INSERT INTO dbo.StockItems (StockItemId, ProductId, SizeId, AvailableQuantity) VALUES
    (1, 1, 3, 20), (2, 1, 4, 20), (3, 1, 5, 20), (4, 1, 6, 20), (5, 1, 7, 20), (6, 1, 8, 20),
    (7, 2, 16, 2), (8, 2, 17, 2),
    (9, 3, 2, 30), (10, 3, 3, 30),
    (11, 4, 2, 15), (12, 4, 3, 15),
    (13, 5, 4, 5), (14, 5, 5, 5), (15, 5, 6, 5),
    (16, 6, 1, 4), (17, 6, 2, 4), (18, 6, 3, 4),
    (19, 7, 4, 4), (20, 7, 5, 4), (21, 7, 6, 4), (22, 7, 7, 4),
    (23, 8, 10, 7), (24, 8, 11, 7), (25, 8, 12, 7), (26, 8, 13, 7),
    (27, 9, 1, 7), (28, 9, 2, 7), (29, 9, 3, 7),
    (30, 10, 19, 12), (31, 10, 21, 12),
    (32, 11, 25, 2), (33, 11, 27, 2),
    (34, 12, 21, 5), (35, 12, 25, 5), (36, 12, 27, 5),
    (37, 13, 19, 10), (38, 13, 21, 10), (39, 13, 23, 10), (40, 13, 25, 10), (41, 13, 27, 10),
    (42, 14, 18, 3),
    (43, 15, 21, 23), (44, 15, 25, 23), (45, 15, 27, 23),
    (46, 16, 19, 25), (47, 16, 21, 25), (48, 16, 23, 25),
    (49, 17, 19, 4), (50, 17, 23, 4), (51, 17, 25, 4), (52, 17, 27, 4),
    (53, 18, 18, 9), (54, 18, 23, 9),
    (55, 19, 18, 2), (56, 19, 19, 2),
    (57, 20, 21, 5), (58, 20, 22, 5), (59, 20, 23, 5), (60, 20, 24, 5),
    (61, 21, 18, 16), (62, 21, 19, 16), (63, 21, 23, 16), (64, 21, 25, 16),
    (65, 22, 18, 3), (66, 22, 23, 3),
    (67, 23, 30, 18), (68, 23, 31, 18), (69, 23, 32, 18), (70, 23, 33, 18),
    (71, 24, 23, 50), (72, 24, 24, 50), (73, 24, 25, 50), (74, 24, 26, 50), (75, 24, 27, 50), (76, 24, 29, 50),
    (77, 25, 29, 3), (78, 25, 31, 3), (79, 25, 34, 3),
    (80, 26, 27, 23), (81, 26, 29, 23), (82, 26, 33, 23),
    (83, 27, 31, 15), (84, 27, 33, 15), (85, 27, 34, 15),
    (86, 28, 34, 3),
    (87, 29, 29, 1), (88, 29, 31, 1),
    (89, 30, 31, 20), (90, 30, 33, 20),
    (91, 31, 29, 30), (92, 31, 31, 30);
SET IDENTITY_INSERT dbo.StockItems OFF;
GO

-- Заполнение заказов
SET IDENTITY_INSERT dbo.Orders ON;
INSERT INTO dbo.Orders (OrderId, OrderNumber, OrderDate, UserId) VALUES
    (1, 1, '2026-04-02', 3),
    (2, 2, '2026-04-05', 17),
    (3, 3, '2026-04-08', 7),
    (4, 4, '2026-04-12', 15),
    (5, 5, '2026-04-18', 12),
    (6, 6, '2026-04-22', 9),
    (7, 7, '2026-04-25', 14),
    (8, 8, '2026-04-28', 20),
    (9, 9, '2026-05-05', 5),
    (10, 10, '2026-05-08', 17);
SET IDENTITY_INSERT dbo.Orders OFF;
GO

-- Заполнение состава заказов
SET IDENTITY_INSERT dbo.OrderItems ON;
INSERT INTO dbo.OrderItems (OrderItemId, OrderId, StockItemId, Quantity, UnitPrice) VALUES
    (1, 1, 1, 1, 2190.00),
    (2, 1, 20, 1, 2790.00),
    (3, 2, 30, 1, 25000.00),
    (4, 2, 39, 1, 7500.00),
    (5, 3, 34, 1, 17000.00),
    (6, 3, 57, 1, 8565.00),
    (7, 3, 65, 1, 7795.00),
    (8, 4, 50, 1, 7757.00),
    (9, 4, 48, 1, 12340.00),
    (10, 4, 44, 1, 7130.00),
    (11, 4, 62, 1, 8765.00),
    (12, 4, 32, 1, 15000.00),
    (13, 5, 77, 1, 9567.00),
    (14, 5, 87, 1, 21500.00),
    (15, 5, 73, 1, 7890.00),
    (16, 6, 80, 1, 24569.00),
    (17, 6, 89, 1, 14567.00),
    (18, 6, 91, 1, 15670.00),
    (19, 7, 16, 1, 4290.00),
    (20, 7, 2, 2, 2190.00),
    (21, 7, 24, 1, 1690.00),
    (22, 8, 86, 1, 25625.00),
    (23, 8, 75, 3, 7890.00),
    (24, 8, 70, 2, 6550.00),
    (25, 9, 7, 1, 2490.00),
    (26, 9, 14, 2, 3190.00),
    (27, 10, 53, 1, 7550.00),
    (28, 10, 43, 1, 7130.00),
    (29, 10, 46, 1, 12340.00),
    (30, 10, 61, 2, 8765.00);
SET IDENTITY_INSERT dbo.OrderItems OFF;
GO

-- Контрольная проверка количества импортированных записей
SELECT N'Roles' AS TableName, COUNT(*) AS RowsCount FROM dbo.Roles
UNION ALL SELECT N'Users', COUNT(*) FROM dbo.Users
UNION ALL SELECT N'Categories', COUNT(*) FROM dbo.Categories
UNION ALL SELECT N'Subcategories', COUNT(*) FROM dbo.Subcategories
UNION ALL SELECT N'Manufacturers', COUNT(*) FROM dbo.Manufacturers
UNION ALL SELECT N'Products', COUNT(*) FROM dbo.Products
UNION ALL SELECT N'Sizes', COUNT(*) FROM dbo.Sizes
UNION ALL SELECT N'StockItems', COUNT(*) FROM dbo.StockItems
UNION ALL SELECT N'Orders', COUNT(*) FROM dbo.Orders
UNION ALL SELECT N'OrderItems', COUNT(*) FROM dbo.OrderItems;
GO
