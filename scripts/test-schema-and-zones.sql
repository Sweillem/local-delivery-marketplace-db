-- Test script for the schema and admin-zones scripts. Run it in a query window that is connected
-- to LocalDeliveryMarketplace_Team_XX, after creating every object in those two scripts.
-- Run Part A alone first, then Part B as one block (no GO inside it).

-- ---------- Part A ----------
EXEC createAllTables;
GO

-- ---------- Part B ----------
DECLARE @rc int, @today date = CAST(GETDATE() AS date);

-- users 1..7: super admin, zone admin, three partners, a customer, a rider
INSERT INTO Users (first_name, last_name, username, password, email) VALUES
    ('Sara',  'Admin',     'sara',  'pass', 'sara@test.com'),
    ('Omar',  'ZoneAdmin', 'omar',  'pass', 'omar@test.com'),
    ('Pat',   'PartnerA',  'pat',   'pass', 'pat@test.com'),
    ('Paula', 'PartnerB',  'paula', 'pass', 'paula@test.com'),
    ('Peter', 'PartnerC',  'peter', 'pass', 'peter@test.com'),
    ('Cora',  'Customer',  'cora',  'pass', 'cora@test.com'),
    ('Rami',  'Rider',     'rami',  'pass', 'rami@test.com');
INSERT INTO Admin (admin_id) VALUES (1);                  -- Super Admin by default

-- Create_Zone
EXEC @rc = Create_Zone 'Maadi',   25.00, 1;  SELECT @rc AS expect_0;
EXEC @rc = Create_Zone 'Zamalek', 30.00, 1;  SELECT @rc AS expect_0;
EXEC @rc = Create_Zone 'Maadi',   40.00, 1;  SELECT @rc AS expect_minus_2;
EXEC @rc = Create_Zone 'Dokki',   -5.00, 1;  SELECT @rc AS expect_minus_1;

INSERT INTO Admin (admin_id, role, zone_id) VALUES (2, 'Zone Admin', 2);
EXEC @rc = Create_Zone 'Dokki', 20.00, 2;    SELECT @rc AS expect_minus_3;

-- Update_Zone_Fee
EXEC @rc = Update_Zone_Fee 2, 35.00, 2;      SELECT @rc AS expect_minus_3;
EXEC @rc = Update_Zone_Fee 2, -1.00, 1;      SELECT @rc AS expect_minus_1;
EXEC @rc = Update_Zone_Fee 2, 35.00, 1;      SELECT @rc AS expect_0;
SELECT * FROM Zone;                          -- Maadi 25.00, Zamalek 35.00

-- two Active businesses in Maadi, one Pending business in Zamalek
INSERT INTO Partner  (partner_id)  VALUES (3), (4), (5);
INSERT INTO Customer (customer_id) VALUES (6);
INSERT INTO Rider (rider_id, vehicle_type, plate_no, license_no, zone_id)
VALUES (7, 'Motorcycle', 'ABC123', 'LIC001', 1);
INSERT INTO Business (name, opening_hour, closing_hour, expected_delivery_time,
                      status, partner_id, zone_id) VALUES
    ('Koshary Corner', '00:00', '00:00', 30, 'Active',  3, 1),
    ('Care Pharmacy',  '00:00', '00:00', 20, 'Active',  4, 1),
    ('Nile Grill',     '00:00', '00:00', 40, 'Pending', 5, 2);
INSERT INTO Restaurant (business_id, cuisine_type, food_category) VALUES
    (1, 'Egyptian', 'Fast Food'), (3, 'Egyptian', 'Grills');
INSERT INTO Pharmacy (business_id, pharmacy_type) VALUES (2, 'Retail');
INSERT INTO Product (name, category, price, business_id) VALUES
    ('Koshary', 'Meals', 50.00, 1), ('Lentil Soup', 'Soups', 30.00, 1),
    ('Vitamin C', 'Vitamins', 100.00, 2);

-- order 1: both businesses, paid by Wallet. order 2: Koshary Corner only, Cash, voucher
INSERT INTO Address (description, customer_id, zone_id) VALUES ('Street 9, Maadi', 6, 1);
INSERT INTO Voucher (promo_code, is_percentage, amount, expiry_date, status, customer_id)
VALUES ('SAVE50', 0, 50.00, '2027-12-31', 'Used', 6);
INSERT INTO Cart (status, customer_id, address_id) VALUES
    ('Checked Out', 6, 1), ('Checked Out', 6, 1);
INSERT INTO CartItem (cart_id, product_id, quantity, notes, unit_price) VALUES
    (1, 1, 4, NULL, 50.00), (1, 3, 1, NULL, 100.00), (2, 1, 3, NULL, 50.00);
INSERT INTO Orders (order_date, total_amount, cart_id, zone_id)
VALUES (GETDATE(), 350.00, 1, 1);
INSERT INTO Orders (order_date, discount_amount, total_amount, cart_id, zone_id, voucher_id)
VALUES (GETDATE(), 50.00, 125.00, 2, 1, 1);
INSERT INTO SubOrder (status, total_price, delivery_fee, order_id, business_id) VALUES
    ('Assigned', 200.00, 25.00, 1, 1),
    ('Assigned', 100.00, 25.00, 1, 2),
    ('Assigned', 150.00, 25.00, 2, 1);
INSERT INTO Delivery (assigned_at, suborder_id, rider_id) VALUES
    (GETDATE(), 1, 7), (GETDATE(), 2, 7), (GETDATE(), 3, 7);
INSERT INTO Payment (amount, method, transaction_date, order_id) VALUES
    (350.00, 'Wallet', GETDATE(), 1), (125.00, 'Cash', GETDATE(), 2);

-- BEFORE the suspension
SELECT * FROM BusinessesPerZone;                         -- Maadi 2, Zamalek 0
SELECT * FROM dbo.ZoneOrderReport(1, @today, @today);    -- 2 orders, 237.50, 45.00
SELECT * FROM dbo.Daily_Revenue_Report(@today);
-- Maadi / Restaurant: 2 suborders, 350.00, 50.00, 35.00
-- Maadi / Pharmacy:   1 suborder,  100.00, 25.00, 10.00

-- Suspend_Business
EXEC @rc = Suspend_Business 1, 2, 'Expired licence';  SELECT @rc AS expect_minus_3;
EXEC @rc = Suspend_Business 3, 1, 'Expired licence';  SELECT @rc AS expect_minus_4;
EXEC @rc = Suspend_Business 1, 1, '   ';              SELECT @rc AS expect_minus_1;
EXEC @rc = Suspend_Business 1, 1, 'Expired licence';  SELECT @rc AS expect_0;
EXEC @rc = Suspend_Business 1, 1, 'Expired licence';  SELECT @rc AS expect_minus_4;

-- AFTER the suspension
SELECT business_id, name, status, suspension_reason FROM Business;
-- 1 Suspended 'Expired licence', 2 Active, 3 Pending
SELECT product_id, name, is_available FROM Product;      -- 0, 0, 1
SELECT suborder_id, order_id, status FROM SubOrder;      -- Cancelled, Assigned, Cancelled
SELECT order_id, status, voucher_id FROM Orders;         -- 1 Placed, 2 Cancelled (NULL)
SELECT order_id, method, amount, refunded_amount FROM Payment;  -- 225.00 and 125.00
SELECT customer_id, wallet_balance FROM Customer;        -- 225.00 (Cash is not credited)
SELECT voucher_id, promo_code, status FROM Voucher;      -- Unused again
SELECT * FROM BusinessesPerZone;                         -- Maadi 1, Zamalek 0
SELECT * FROM dbo.ZoneOrderReport(1, @today, @today);    -- 1 order, 350.00, 10.00
SELECT * FROM dbo.ZoneOrderReport(2, @today, @today);    -- 0 orders, NULL, 0.00
SELECT * FROM dbo.ZoneOrderReport(1, @today, DATEADD(day, -1, @today));  -- empty
SELECT * FROM dbo.Daily_Revenue_Report(@today);          -- only Maadi / Pharmacy

-- Reinstate_Business
EXEC @rc = Reinstate_Business 1, 2;   SELECT @rc AS expect_minus_3;
EXEC @rc = Reinstate_Business 2, 1;   SELECT @rc AS expect_minus_4;
EXEC @rc = Reinstate_Business 1, 1;   SELECT @rc AS expect_0;
SELECT business_id, name, status, suspension_reason FROM Business;  -- 1 Active, NULL
SELECT product_id, name, is_available FROM Product;      -- still 0, 0, 1

-- clearAllTables: everything empty, and the next identity is 1 again
EXEC @rc = clearAllTables;            SELECT @rc AS expect_0;
INSERT INTO Zone (zone_name, delivery_fee) VALUES ('Test', 10.00);
SELECT * FROM Zone;                                      -- zone_id = 1
EXEC clearAllTables;
