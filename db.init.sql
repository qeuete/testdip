-- Clean initialization script for FoodStoreDB
-- Replaces the broken db.sql with proper batch ordering and no stray tokens.

IF DB_ID('FoodStoreDB') IS NULL
    CREATE DATABASE FoodStoreDB;
GO

USE FoodStoreDB;
GO

-- ============================================================
-- TABLES
-- ============================================================

CREATE TABLE Manufacturers (
    IdManufacturer INT PRIMARY KEY IDENTITY(1,1),
    Name VARCHAR(150) NOT NULL,
    Deleted BIT NOT NULL DEFAULT 0
);

CREATE TABLE Categories (
    IdCategory INT PRIMARY KEY IDENTITY(1,1),
    Name VARCHAR(100) NOT NULL,
    Deleted BIT NOT NULL DEFAULT 0
);

CREATE TABLE Products (
    IdProduct INT PRIMARY KEY IDENTITY(1,1),
    Name VARCHAR(200) NOT NULL,
    Article VARCHAR(50) NOT NULL UNIQUE,
    CategoryId INT NOT NULL FOREIGN KEY REFERENCES Categories(IdCategory),
    ManufacturerId INT NOT NULL FOREIGN KEY REFERENCES Manufacturers(IdManufacturer),
    Unit VARCHAR(20) NOT NULL,
    VolumeOrWeight DECIMAL(10,2) NOT NULL,
    Description VARCHAR(MAX) NOT NULL,
    Image VARCHAR(255),
    Price DECIMAL(10,2) NOT NULL,
    Quantity INT NOT NULL DEFAULT 0,
    IsAvailable BIT NOT NULL DEFAULT 1,
    Deleted BIT NOT NULL DEFAULT 0,
    CaloriesKcal DECIMAL(6,1),
    ProteinG DECIMAL(6,2),
    FatG DECIMAL(6,2),
    CarbsG DECIMAL(6,2),
    Composition VARCHAR(MAX) NOT NULL DEFAULT ''
);

CREATE TABLE Roles (
    IdRole INT PRIMARY KEY IDENTITY(1,1),
    Name VARCHAR(50) NOT NULL
);

CREATE TABLE Users (
    IdUser INT PRIMARY KEY IDENTITY(1,1),
    Surname VARCHAR(200) NOT NULL,
    Name VARCHAR(200) NOT NULL,
    MiddleName VARCHAR(200),
    Email VARCHAR(150) NOT NULL UNIQUE,
    Phone VARCHAR(20) NOT NULL,
    PasswordHash VARCHAR(500) NOT NULL,
    RoleId INT NOT NULL FOREIGN KEY REFERENCES Roles(IdRole),
    Deleted BIT NOT NULL DEFAULT 0,
    ResetToken VARCHAR(200) NULL,
    ResetTokenExpires DATETIME NULL
);

CREATE TABLE UserAddresses (
    IdAddress INT PRIMARY KEY IDENTITY(1,1),
    UserId INT NOT NULL FOREIGN KEY REFERENCES Users(IdUser),
    City VARCHAR(100) NOT NULL,
    Street VARCHAR(100) NOT NULL,
    House VARCHAR(20) NOT NULL,
    Apartament VARCHAR(20),
    CourierComment VARCHAR(500),
    Deleted BIT NOT NULL DEFAULT 0
);

CREATE TABLE DeliveryTimeSlots (
    IdDeliverySlot INT PRIMARY KEY IDENTITY(1,1),
    TimeRange VARCHAR(50) NOT NULL,
    Deleted BIT NOT NULL DEFAULT 0
);

CREATE TABLE OrderStatuses (
    IdOrderStatus INT IDENTITY(1,1) PRIMARY KEY,
    Name VARCHAR(50) NOT NULL,
    Deleted BIT NOT NULL DEFAULT 0
);

CREATE TABLE UserCards (
    IdUserCard INT PRIMARY KEY IDENTITY(1,1),
    UserId INT NOT NULL FOREIGN KEY REFERENCES Users(IdUser),
    CardNumber CHAR(16) NOT NULL CHECK (CardNumber NOT LIKE '%[^0-9]%'),
    ExpiryDate CHAR(5) NOT NULL CHECK (ExpiryDate LIKE '[0-1][0-9]/[0-9][0-9]'),
    CVV CHAR(3) NOT NULL CHECK (CVV NOT LIKE '%[^0-9]%'),
    Deleted BIT NOT NULL DEFAULT 0
);

CREATE TABLE Orders (
    IdOrder INT PRIMARY KEY IDENTITY(1,1),
    UserId INT NOT NULL FOREIGN KEY REFERENCES Users(IdUser),
    OrderDate DATETIME NOT NULL DEFAULT GETDATE(),
    TotalAmount DECIMAL(10,2) NOT NULL,
    DeliveryDate DATE NOT NULL,
    DeliverySlotId INT NOT NULL FOREIGN KEY REFERENCES DeliveryTimeSlots(IdDeliverySlot),
    OrderStatusId INT NOT NULL FOREIGN KEY REFERENCES OrderStatuses(IdOrderStatus),
    AddressId INT NOT NULL FOREIGN KEY REFERENCES UserAddresses(IdAddress),
    UserCardId INT NOT NULL FOREIGN KEY REFERENCES UserCards(IdUserCard),
    CourierId INT NULL FOREIGN KEY REFERENCES Users(IdUser)
);

CREATE TABLE OrderDetails (
    IdOrderDetail INT PRIMARY KEY IDENTITY(1,1),
    OrderId INT NOT NULL FOREIGN KEY REFERENCES Orders(IdOrder),
    ProductId INT NOT NULL FOREIGN KEY REFERENCES Products(IdProduct),
    Quantity INT NOT NULL,
    Price DECIMAL(10,2) NOT NULL
);

CREATE TABLE Cart (
    IdCart INT PRIMARY KEY IDENTITY(1,1),
    UserId INT NOT NULL FOREIGN KEY REFERENCES Users(IdUser),
    ProductId INT NOT NULL FOREIGN KEY REFERENCES Products(IdProduct),
    Quantity INT NOT NULL,
    Price DECIMAL(10, 2) NOT NULL DEFAULT 0
);

CREATE TABLE Favorites (
    IdFavorite INT PRIMARY KEY IDENTITY(1,1),
    UserId INT NOT NULL FOREIGN KEY REFERENCES Users(IdUser),
    ProductId INT NOT NULL FOREIGN KEY REFERENCES Products(IdProduct)
);

CREATE TABLE Reviews (
    IdReview INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NOT NULL FOREIGN KEY REFERENCES Users(IdUser),
    ProductId INT NOT NULL FOREIGN KEY REFERENCES Products(IdProduct),
    Rating INT NOT NULL CHECK (Rating BETWEEN 1 AND 5),
    Comment VARCHAR(1000),
    CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
    Deleted BIT NOT NULL DEFAULT 0
);

CREATE TABLE ReviewImages (
    IdReviewImage INT IDENTITY(1,1) PRIMARY KEY,
    ReviewId INT NOT NULL FOREIGN KEY REFERENCES Reviews(IdReview) ON DELETE CASCADE,
    ImageUrl VARCHAR(255) NOT NULL
);

CREATE TABLE ChatSessions (
    IdChat INT IDENTITY(1,1) PRIMARY KEY,
    CustomerUserId INT NULL FOREIGN KEY REFERENCES Users(IdUser),
    AssignedAgentId INT NULL FOREIGN KEY REFERENCES Users(IdUser),
    Status VARCHAR(20) NOT NULL DEFAULT 'open',
    Priority INT NOT NULL DEFAULT 0,
    StartedAt DATETIME NOT NULL DEFAULT GETDATE(),
    ClosedAt DATETIME NULL,
    LastMessageAt DATETIME NOT NULL DEFAULT GETDATE(),
    Deleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION
);

CREATE TABLE ChatMessages (
    IdMessage BIGINT IDENTITY(1,1) PRIMARY KEY,
    ChatId INT NOT NULL FOREIGN KEY REFERENCES ChatSessions(IdChat) ON DELETE CASCADE,
    SenderUserId INT NULL FOREIGN KEY REFERENCES Users(IdUser),
    SenderRole VARCHAR(20) NOT NULL,
    MessageType VARCHAR(20) NOT NULL DEFAULT 'text',
    Body VARCHAR(MAX) NULL,
    CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
    EditedAt DATETIME NULL,
    IsDeleted BIT NOT NULL DEFAULT 0
);

CREATE TABLE ChatEvents (
    IdEvent BIGINT IDENTITY(1,1) PRIMARY KEY,
    ChatId INT NOT NULL FOREIGN KEY REFERENCES ChatSessions(IdChat) ON DELETE CASCADE,
    ActorUserId INT NULL FOREIGN KEY REFERENCES Users(IdUser),
    EventType VARCHAR(50) NOT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
);

CREATE TABLE AgentPresence (
    AgentUserId INT PRIMARY KEY FOREIGN KEY REFERENCES Users(IdUser),
    CurrentActive INT NOT NULL DEFAULT 0,
    MaxActive INT NOT NULL DEFAULT 5,
    UpdatedAt DATETIME NOT NULL DEFAULT GETDATE()
);
GO

-- ============================================================
-- SEED DATA (lookup tables)
-- ============================================================

INSERT INTO Roles (Name) VALUES ('Customer'), ('Admin'), ('Manager'), ('Courier');
GO

INSERT INTO DeliveryTimeSlots (TimeRange) VALUES ('10:00-18:00'), ('18:00-22:00');
GO

INSERT INTO OrderStatuses (Name) VALUES
    (N'Оформлен'), (N'В работе'), (N'В пути'),
    (N'Доставлен'), (N'Завершен'), (N'Отменен');
GO

INSERT INTO Categories (Name) VALUES
    (N'Завтраки'), (N'Салаты'), (N'Супы'), (N'Вторые блюда'), (N'Десерты'),
    (N'Сытная выпечка'), (N'Сладкая выпечка'), (N'Горячие напитки'),
    (N'Напитки'), (N'Холодные напитки');
GO

INSERT INTO Manufacturers (Name) VALUES
    (N'Войтех Чешнер'), (N'Александр Матюнькин'), (N'Комаров Макар'),
    (N'Журавлев Максим'), (N'Родионова Елизавета'), (N'Калашникова Виктория'),
    (N'Лука Маринелли'), (N'Сергей Пономарёв'), (N'Макарова Таисия'),
    (N'Романова Ксения'), (N'Прочее');
GO

-- ============================================================
-- STORED PROCEDURES
-- ============================================================

CREATE PROCEDURE Chat_GetQueue
AS
BEGIN
    SELECT IdChat, CustomerUserId, StartedAt, LastMessageAt, Priority, RowVersion
    FROM ChatSessions
    WHERE Status = 'open' AND AssignedAgentId IS NULL
    ORDER BY Priority DESC, LastMessageAt DESC;
END
GO

CREATE PROCEDURE Chat_Claim
    @ChatId INT,
    @AgentId INT
AS
BEGIN
    UPDATE ChatSessions
    SET AssignedAgentId = @AgentId,
        LastMessageAt = GETDATE()
    WHERE IdChat = @ChatId
      AND AssignedAgentId IS NULL
      AND Status = 'open';

    UPDATE AgentPresence
    SET CurrentActive = CurrentActive + 1,
        UpdatedAt = GETDATE()
    WHERE AgentUserId = @AgentId;

    INSERT INTO ChatEvents (ChatId, ActorUserId, EventType)
    VALUES (@ChatId, @AgentId, 'claimed');
END
GO

CREATE PROCEDURE Chat_Close
    @ChatId INT,
    @ActorId INT
AS
BEGIN
    UPDATE ChatSessions
    SET Status = 'closed',
        ClosedAt = GETDATE()
    WHERE IdChat = @ChatId AND Status = 'open';

    UPDATE AgentPresence
    SET CurrentActive = CASE WHEN CurrentActive > 0 THEN CurrentActive - 1 ELSE 0 END,
        UpdatedAt = GETDATE()
    WHERE AgentUserId = (SELECT AssignedAgentId FROM ChatSessions WHERE IdChat = @ChatId);

    INSERT INTO ChatEvents (ChatId, ActorUserId, EventType)
    VALUES (@ChatId, @ActorId, 'closed');
END
GO

-- ============================================================
-- TRIGGER
-- ============================================================

CREATE TRIGGER TRG_Cleanup_OldChatMessages
ON ChatMessages
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM ChatMessages
    WHERE CreatedAt < DATEADD(YEAR, -1, GETDATE());
END
GO
