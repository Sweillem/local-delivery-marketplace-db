/* Databases I - Winter 2026 - Milestone 2 - Local Business Delivery and Fulfillment Management System
   Database creation and the four structural procedures
   Author: Ahmed Sweillem. Replace XX with the team number. */

-- 4.1.a  Database statement
CREATE DATABASE LocalDeliveryMarketplace_Team_XX;
GO
USE LocalDeliveryMarketplace_Team_XX;
GO

-- 4.1.b  createAllTables
CREATE PROCEDURE createAllTables
AS
BEGIN
    -- 3.1
    CREATE TABLE Zone (
        zone_id      int IDENTITY(1,1) PRIMARY KEY,
        zone_name    varchar(50)   NOT NULL UNIQUE,
        delivery_fee decimal(10,2) NOT NULL CHECK (delivery_fee >= 0)
    );

    -- 3.2
    CREATE TABLE Users (
        user_id        int IDENTITY(1,1) PRIMARY KEY,
        first_name     varchar(30)  NOT NULL,
        middle_name    varchar(30),
        last_name      varchar(30)  NOT NULL,
        username       varchar(30)  NOT NULL UNIQUE,
        password       varchar(30)  NOT NULL,
        email          varchar(100) NOT NULL UNIQUE,
        dob            date,
        account_status varchar(20)  NOT NULL DEFAULT 'Active'
    );

    -- 3.3
    CREATE TABLE User_Phone (
        user_id int      NOT NULL,
        phone   char(11) NOT NULL,
        PRIMARY KEY (user_id, phone),
        FOREIGN KEY (user_id) REFERENCES Users(user_id)
    );

    -- 3.4
    CREATE TABLE Admin (
        admin_id int PRIMARY KEY,
        role     varchar(20) NOT NULL DEFAULT 'Super Admin',
        zone_id  int,
        FOREIGN KEY (admin_id) REFERENCES Users(user_id),
        FOREIGN KEY (zone_id)  REFERENCES Zone(zone_id)
    );

    -- 3.5
    CREATE TABLE Partner (
        partner_id int PRIMARY KEY,
        FOREIGN KEY (partner_id) REFERENCES Users(user_id)
    );

    -- 3.6
    CREATE TABLE Rider (
        rider_id     int PRIMARY KEY,
        vehicle_type varchar(30) NOT NULL,
        plate_no     varchar(15) NOT NULL UNIQUE,
        license_no   varchar(20) NOT NULL UNIQUE,
        is_available bit         NOT NULL DEFAULT 1,
        zone_id      int         NOT NULL,
        FOREIGN KEY (rider_id) REFERENCES Users(user_id),
        FOREIGN KEY (zone_id)  REFERENCES Zone(zone_id)
    );

    -- 3.7
    CREATE TABLE Customer (
        customer_id    int PRIMARY KEY,
        wallet_balance decimal(10,2) NOT NULL DEFAULT 0 CHECK (wallet_balance >= 0),
        FOREIGN KEY (customer_id) REFERENCES Users(user_id)
    );

    -- 3.8
    CREATE TABLE Address (
        address_id  int IDENTITY(1,1) PRIMARY KEY,
        description varchar(150) NOT NULL,
        is_active   bit          NOT NULL DEFAULT 1,
        customer_id int          NOT NULL,
        zone_id     int          NOT NULL,
        FOREIGN KEY (customer_id) REFERENCES Customer(customer_id),
        FOREIGN KEY (zone_id)     REFERENCES Zone(zone_id)
    );

    -- 3.9
    CREATE TABLE Card (
        card_id          int IDENTITY(1,1) PRIMARY KEY,
        card_no          char(16)     NOT NULL,
        card_holder_name varchar(100) NOT NULL,
        expiration_date  date         NOT NULL,
        customer_id      int          NOT NULL,
        FOREIGN KEY (customer_id) REFERENCES Customer(customer_id),
        UNIQUE (customer_id, card_no)
    );

    -- 3.10
    CREATE TABLE Business (
        business_id            int IDENTITY(1,1) PRIMARY KEY,
        name                   varchar(100) NOT NULL,
        description            varchar(255),
        link_website           varchar(255),
        opening_hour           time         NOT NULL,
        closing_hour           time         NOT NULL,
        expected_delivery_time int          NOT NULL CHECK (expected_delivery_time > 0),
        status                 varchar(20)  NOT NULL DEFAULT 'Pending',
        suspension_reason      varchar(255),
        partner_id             int          NOT NULL UNIQUE,
        zone_id                int          NOT NULL,
        FOREIGN KEY (partner_id) REFERENCES Partner(partner_id),
        FOREIGN KEY (zone_id)    REFERENCES Zone(zone_id)
    );

    -- 3.11
    CREATE TABLE Business_Phone (
        business_id int      NOT NULL,
        phone       char(11) NOT NULL,
        PRIMARY KEY (business_id, phone),
        FOREIGN KEY (business_id) REFERENCES Business(business_id)
    );

    -- 3.12
    CREATE TABLE Restaurant (
        business_id   int PRIMARY KEY,
        cuisine_type  varchar(50) NOT NULL,
        food_category varchar(50) NOT NULL,
        FOREIGN KEY (business_id) REFERENCES Business(business_id)
    );

    -- 3.13
    CREATE TABLE Pharmacy (
        business_id   int PRIMARY KEY,
        pharmacy_type varchar(50) NOT NULL,
        FOREIGN KEY (business_id) REFERENCES Business(business_id)
    );

    -- 3.14
    CREATE TABLE Blacklist (
        customer_id int PRIMARY KEY,
        admin_id    int          NOT NULL,
        reason      varchar(255) NOT NULL,
        FOREIGN KEY (customer_id) REFERENCES Customer(customer_id),
        FOREIGN KEY (admin_id)    REFERENCES Admin(admin_id)
    );

    -- 3.15
    CREATE TABLE Product (
        product_id      int IDENTITY(1,1) PRIMARY KEY,
        name            varchar(100)  NOT NULL,
        description     varchar(255),
        category        varchar(50)   NOT NULL,
        price           decimal(10,2) NOT NULL CHECK (price > 0),
        discount_amount decimal(10,2) NOT NULL DEFAULT 0,
        is_available    bit           NOT NULL DEFAULT 1,
        business_id     int           NOT NULL,
        FOREIGN KEY (business_id) REFERENCES Business(business_id),
        CHECK (discount_amount >= 0 AND discount_amount <= 0.5 * price)
    );

    -- 3.16
    CREATE TABLE Favorite_Business (
        customer_id int NOT NULL,
        business_id int NOT NULL,
        PRIMARY KEY (customer_id, business_id),
        FOREIGN KEY (customer_id) REFERENCES Customer(customer_id),
        FOREIGN KEY (business_id) REFERENCES Business(business_id)
    );

    -- 3.17
    CREATE TABLE Favorite_Product (
        customer_id int NOT NULL,
        product_id  int NOT NULL,
        PRIMARY KEY (customer_id, product_id),
        FOREIGN KEY (customer_id) REFERENCES Customer(customer_id),
        FOREIGN KEY (product_id)  REFERENCES Product(product_id)
    );

    -- 3.18
    CREATE TABLE Voucher (
        voucher_id    int IDENTITY(1,1) PRIMARY KEY,
        promo_code    varchar(30)   NOT NULL UNIQUE,
        is_percentage bit           NOT NULL,
        amount        decimal(10,2) NOT NULL CHECK (amount > 0),
        expiry_date   date          NOT NULL,
        status        varchar(20)   NOT NULL DEFAULT 'Unused',
        customer_id   int           NOT NULL,
        FOREIGN KEY (customer_id) REFERENCES Customer(customer_id)
    );

    -- 3.19
    CREATE TABLE Cart (
        cart_id     int IDENTITY(1,1) PRIMARY KEY,
        status      varchar(20) NOT NULL DEFAULT 'Active',
        created_at  datetime    NOT NULL DEFAULT GETDATE(),
        customer_id int         NOT NULL,
        address_id  int         NOT NULL,
        FOREIGN KEY (customer_id) REFERENCES Customer(customer_id),
        FOREIGN KEY (address_id)  REFERENCES Address(address_id)
    );

    -- 3.20
    CREATE TABLE CartItem (
        cart_id    int NOT NULL,
        product_id int NOT NULL,
        quantity   int NOT NULL CHECK (quantity BETWEEN 1 AND 10),
        notes      varchar(255),
        unit_price decimal(10,2),
        PRIMARY KEY (cart_id, product_id),
        FOREIGN KEY (cart_id)    REFERENCES Cart(cart_id),
        FOREIGN KEY (product_id) REFERENCES Product(product_id)
    );

    -- 3.21
    CREATE TABLE Orders (
        order_id        int IDENTITY(1,1) PRIMARY KEY,
        order_date      datetime      NOT NULL,
        status          varchar(20)   NOT NULL DEFAULT 'Placed',
        discount_amount decimal(10,2) NOT NULL DEFAULT 0,
        total_amount    decimal(10,2) NOT NULL,
        cart_id         int           NOT NULL UNIQUE,
        zone_id         int           NOT NULL,
        voucher_id      int,
        FOREIGN KEY (cart_id)    REFERENCES Cart(cart_id),
        FOREIGN KEY (zone_id)    REFERENCES Zone(zone_id),
        FOREIGN KEY (voucher_id) REFERENCES Voucher(voucher_id)
    );

    -- 3.22
    CREATE TABLE SubOrder (
        suborder_id  int IDENTITY(1,1) PRIMARY KEY,
        status       varchar(20)   NOT NULL DEFAULT 'Placed',
        total_price  decimal(10,2) NOT NULL,
        delivery_fee decimal(10,2) NOT NULL,
        order_id     int           NOT NULL,
        business_id  int           NOT NULL,
        FOREIGN KEY (order_id)    REFERENCES Orders(order_id),
        FOREIGN KEY (business_id) REFERENCES Business(business_id),
        UNIQUE (order_id, business_id)
    );

    -- 3.23
    CREATE TABLE Delivery (
        delivery_id   int IDENTITY(1,1) PRIMARY KEY,
        assigned_at   datetime NOT NULL,
        picked_up_at  datetime,
        delivered_at  datetime,
        tracking_time int,
        rider_rating  int CHECK (rider_rating BETWEEN 1 AND 5),
        suborder_id   int NOT NULL UNIQUE,
        rider_id      int NOT NULL,
        FOREIGN KEY (suborder_id) REFERENCES SubOrder(suborder_id),
        FOREIGN KEY (rider_id)    REFERENCES Rider(rider_id)
    );

    -- 3.24
    CREATE TABLE Payment (
        payment_id       int IDENTITY(1,1) PRIMARY KEY,
        amount           decimal(10,2) NOT NULL,
        currency         varchar(3)    NOT NULL DEFAULT 'EGP',
        method           varchar(20)   NOT NULL,
        transaction_date datetime      NOT NULL,
        refunded_amount  decimal(10,2) NOT NULL DEFAULT 0,
        order_id         int           NOT NULL UNIQUE,
        card_id          int,
        FOREIGN KEY (order_id) REFERENCES Orders(order_id),
        FOREIGN KEY (card_id)  REFERENCES Card(card_id),
        CHECK (refunded_amount <= amount)
    );

    -- 3.25
    CREATE TABLE Feedback (
        feedback_id   int IDENTITY(1,1) PRIMARY KEY,
        headline      varchar(100) NOT NULL,
        description   varchar(500),
        rating        int          NOT NULL CHECK (rating BETWEEN 1 AND 5),
        feedback_date datetime     NOT NULL DEFAULT GETDATE(),
        suborder_id   int          NOT NULL UNIQUE,
        FOREIGN KEY (suborder_id) REFERENCES SubOrder(suborder_id)
    );

    RETURN 0;
END
GO

-- 4.1.c  dropAllTables
CREATE PROCEDURE dropAllTables
AS
BEGIN
    DROP TABLE IF EXISTS Feedback;
    DROP TABLE IF EXISTS Payment;
    DROP TABLE IF EXISTS Delivery;
    DROP TABLE IF EXISTS SubOrder;
    DROP TABLE IF EXISTS Orders;
    DROP TABLE IF EXISTS CartItem;
    DROP TABLE IF EXISTS Cart;
    DROP TABLE IF EXISTS Voucher;
    DROP TABLE IF EXISTS Favorite_Product;
    DROP TABLE IF EXISTS Favorite_Business;
    DROP TABLE IF EXISTS Product;
    DROP TABLE IF EXISTS Blacklist;
    DROP TABLE IF EXISTS Pharmacy;
    DROP TABLE IF EXISTS Restaurant;
    DROP TABLE IF EXISTS Business_Phone;
    DROP TABLE IF EXISTS Business;
    DROP TABLE IF EXISTS Card;
    DROP TABLE IF EXISTS Address;
    DROP TABLE IF EXISTS Customer;
    DROP TABLE IF EXISTS Rider;
    DROP TABLE IF EXISTS Partner;
    DROP TABLE IF EXISTS Admin;
    DROP TABLE IF EXISTS User_Phone;
    DROP TABLE IF EXISTS Users;
    DROP TABLE IF EXISTS Zone;

    RETURN 0;
END
GO

-- 4.1.d  dropAllProceduresFunctionsViews
CREATE PROCEDURE dropAllProceduresFunctionsViews
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @sql nvarchar(max) = N'';

    -- every stored procedure except this one
    SELECT @sql = @sql + N'DROP PROCEDURE ' + QUOTENAME(name) + N'; '
    FROM sys.objects
    WHERE type = 'P' AND is_ms_shipped = 0 AND object_id <> @@PROCID;

    -- every function: FN = scalar, IF = inline table-valued, TF = multi-statement
    SELECT @sql = @sql + N'DROP FUNCTION ' + QUOTENAME(name) + N'; '
    FROM sys.objects
    WHERE type IN ('FN', 'IF', 'TF') AND is_ms_shipped = 0;

    -- every view
    SELECT @sql = @sql + N'DROP VIEW ' + QUOTENAME(name) + N'; '
    FROM sys.objects
    WHERE type = 'V' AND is_ms_shipped = 0;

    EXEC sp_executesql @sql;

    RETURN 0;
END
GO

-- 4.1.e  clearAllTables
CREATE PROCEDURE clearAllTables
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @sql nvarchar(max) = N'';

    BEGIN TRY
        BEGIN TRANSACTION;

        -- children before parents (reverse of the creation order)
        DELETE FROM Feedback;
        DELETE FROM Payment;
        DELETE FROM Delivery;
        DELETE FROM SubOrder;
        DELETE FROM Orders;
        DELETE FROM CartItem;
        DELETE FROM Cart;
        DELETE FROM Voucher;
        DELETE FROM Favorite_Product;
        DELETE FROM Favorite_Business;
        DELETE FROM Product;
        DELETE FROM Blacklist;
        DELETE FROM Pharmacy;
        DELETE FROM Restaurant;
        DELETE FROM Business_Phone;
        DELETE FROM Business;
        DELETE FROM Card;
        DELETE FROM Address;
        DELETE FROM Customer;
        DELETE FROM Rider;
        DELETE FROM Partner;
        DELETE FROM Admin;
        DELETE FROM User_Phone;
        DELETE FROM Users;
        DELETE FROM Zone;

        -- reset every identity that has already been used, so the next ID is 1
        SELECT @sql = @sql + N'DBCC CHECKIDENT (''' + t.name
                           + N''', RESEED, 0) WITH NO_INFOMSGS; '
        FROM sys.tables t
        JOIN sys.identity_columns ic ON ic.object_id = t.object_id
        WHERE ic.last_value IS NOT NULL;

        EXEC sp_executesql @sql;

        COMMIT TRANSACTION;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        RETURN -1;
    END CATCH
END
GO
