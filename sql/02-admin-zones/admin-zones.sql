/* Databases I - Winter 2026 - Milestone 2 - Local Business Delivery and Fulfillment Management System
   Zones, business moderation and admin reports. Run after 01-schema/schema.sql
   Author: Ahmed Sweillem. Replace XX with the team number. */

USE LocalDeliveryMarketplace_Team_XX;
GO

-- 4.2.b  BusinessesPerZone
CREATE VIEW BusinessesPerZone
AS
SELECT z.zone_id,
       z.zone_name,
       COUNT(b.business_id) AS business_count
FROM Zone z
LEFT JOIN Business b
       ON b.zone_id = z.zone_id
      AND b.status  = 'Active'
GROUP BY z.zone_id, z.zone_name;
GO

-- 4.4.d  Suspend_Business  [Hard]
CREATE PROCEDURE Suspend_Business
    @business_id int,
    @admin_id    int,
    @reason      varchar(255)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @business_status varchar(20),
            @business_zone   int,
            @admin_role      varchar(20),
            @admin_zone      int;

    -- 1) invalid input
    IF @business_id IS NULL OR @admin_id IS NULL
       OR @reason IS NULL OR LTRIM(RTRIM(@reason)) = ''
        RETURN -1;

    SELECT @business_status = status, @business_zone = zone_id
    FROM Business
    WHERE business_id = @business_id;

    IF @business_status IS NULL
        RETURN -1;

    -- 2) scope of the admin (BR-3)
    SELECT @admin_role = role, @admin_zone = zone_id
    FROM Admin
    WHERE admin_id = @admin_id;

    IF @admin_role IS NULL
        RETURN -3;

    IF @admin_role <> 'Super Admin'
       AND (@admin_zone IS NULL OR @admin_zone <> @business_zone)
        RETURN -3;

    -- 3) only an Active business can be suspended
    IF @business_status <> 'Active'
        RETURN -4;

    -- 4) the SubOrders that must be cancelled, with the refund of each one (BR-14)
    DECLARE @affected TABLE (
        suborder_id int PRIMARY KEY,
        order_id    int,
        customer_id int,
        method      varchar(20),
        refund      decimal(10,2)
    );

    INSERT INTO @affected (suborder_id, order_id, customer_id, method, refund)
    SELECT s.suborder_id,
           s.order_id,
           c.customer_id,
           p.method,
           CASE
               WHEN p.payment_id IS NULL THEN 0
               WHEN s.total_price + s.delivery_fee > p.amount - p.refunded_amount
                    THEN p.amount - p.refunded_amount
               ELSE s.total_price + s.delivery_fee
           END
    FROM SubOrder s
    JOIN Orders o       ON o.order_id = s.order_id
    JOIN Cart c         ON c.cart_id  = o.cart_id
    LEFT JOIN Payment p ON p.order_id = o.order_id
    WHERE s.business_id = @business_id
      AND s.status IN ('Placed', 'Assigned');

    BEGIN TRY
        BEGIN TRANSACTION;

        -- 5) suspend the business and hide all of its products
        UPDATE Business
        SET status = 'Suspended',
            suspension_reason = @reason
        WHERE business_id = @business_id;

        UPDATE Product
        SET is_available = 0
        WHERE business_id = @business_id;

        -- 6) cancel the SubOrders
        UPDATE SubOrder
        SET status = 'Cancelled'
        WHERE suborder_id IN (SELECT suborder_id FROM @affected);

        -- 7) record the refunds on the payments
        UPDATE p
        SET refunded_amount = p.refunded_amount + a.refund
        FROM Payment p
        JOIN @affected a ON a.order_id = p.order_id;

        -- 8) credit the wallet, except for Cash payments
        UPDATE c
        SET wallet_balance = c.wallet_balance + r.total_refund
        FROM Customer c
        JOIN (SELECT customer_id, SUM(refund) AS total_refund
              FROM @affected
              WHERE method <> 'Cash'
              GROUP BY customer_id) r ON r.customer_id = c.customer_id;

        -- 9) recompute the status of every affected order (BR-11)
        UPDATE o
        SET status = CASE
                WHEN NOT EXISTS (SELECT 1 FROM SubOrder s
                                 WHERE s.order_id = o.order_id
                                   AND s.status <> 'Cancelled')
                     THEN 'Cancelled'
                WHEN NOT EXISTS (SELECT 1 FROM SubOrder s
                                 WHERE s.order_id = o.order_id
                                   AND s.status NOT IN ('Cancelled', 'Delivered'))
                     THEN 'Delivered'
                WHEN EXISTS (SELECT 1 FROM SubOrder s
                             WHERE s.order_id = o.order_id
                               AND s.status IN ('Picked Up', 'Delivered'))
                     THEN 'In Progress'
                ELSE 'Placed'
            END
        FROM Orders o
        WHERE o.order_id IN (SELECT order_id FROM @affected);

        -- 10) a fully cancelled order gives its voucher back (as in Cancel_Order)
        UPDATE v
        SET status = 'Unused'
        FROM Voucher v
        JOIN Orders o ON o.voucher_id = v.voucher_id
        WHERE o.order_id IN (SELECT order_id FROM @affected)
          AND o.status = 'Cancelled';

        UPDATE Orders
        SET voucher_id = NULL
        WHERE order_id IN (SELECT order_id FROM @affected)
          AND status = 'Cancelled';

        COMMIT TRANSACTION;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        RETURN -1;
    END CATCH
END
GO

-- 4.4.e  Reinstate_Business  [Hard]
CREATE PROCEDURE Reinstate_Business
    @business_id    int,
    @super_admin_id int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @business_status varchar(20);

    -- 1) invalid input
    IF @business_id IS NULL OR @super_admin_id IS NULL
        RETURN -1;

    SELECT @business_status = status
    FROM Business
    WHERE business_id = @business_id;

    IF @business_status IS NULL
        RETURN -1;

    -- 2) Super Admin only
    IF NOT EXISTS (SELECT 1 FROM Admin
                   WHERE admin_id = @super_admin_id AND role = 'Super Admin')
        RETURN -3;

    -- 3) only a Suspended business can be reinstated
    IF @business_status <> 'Suspended'
        RETURN -4;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Business
        SET status = 'Active',
            suspension_reason = NULL
        WHERE business_id = @business_id;

        -- products stay unavailable until the partner re-enables them
        UPDATE Product
        SET is_available = 0
        WHERE business_id = @business_id;

        COMMIT TRANSACTION;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        RETURN -1;
    END CATCH
END
GO

-- 4.4.f  Create_Zone
CREATE PROCEDURE Create_Zone
    @zone_name      varchar(50),
    @delivery_fee   decimal(10,2),
    @super_admin_id int
AS
BEGIN
    SET NOCOUNT ON;

    -- 1) invalid input
    IF @zone_name IS NULL OR LTRIM(RTRIM(@zone_name)) = ''
       OR @delivery_fee IS NULL OR @delivery_fee < 0
       OR @super_admin_id IS NULL
        RETURN -1;

    -- 2) Super Admin only
    IF NOT EXISTS (SELECT 1 FROM Admin
                   WHERE admin_id = @super_admin_id AND role = 'Super Admin')
        RETURN -3;

    -- 3) zone names are unique
    IF EXISTS (SELECT 1 FROM Zone WHERE zone_name = @zone_name)
        RETURN -2;

    INSERT INTO Zone (zone_name, delivery_fee)
    VALUES (@zone_name, @delivery_fee);

    RETURN 0;
END
GO

-- 4.4.g  Update_Zone_Fee
CREATE PROCEDURE Update_Zone_Fee
    @zone_id        int,
    @new_fee        decimal(10,2),
    @super_admin_id int
AS
BEGIN
    SET NOCOUNT ON;

    -- 1) invalid input
    IF @zone_id IS NULL OR @super_admin_id IS NULL
       OR @new_fee IS NULL OR @new_fee < 0
        RETURN -1;

    IF NOT EXISTS (SELECT 1 FROM Zone WHERE zone_id = @zone_id)
        RETURN -1;

    -- 2) Super Admin only
    IF NOT EXISTS (SELECT 1 FROM Admin
                   WHERE admin_id = @super_admin_id AND role = 'Super Admin')
        RETURN -3;

    UPDATE Zone
    SET delivery_fee = @new_fee
    WHERE zone_id = @zone_id;

    RETURN 0;
END
GO

-- 4.4.l  ZoneOrderReport
CREATE FUNCTION ZoneOrderReport
(
    @zone_id   int,
    @from_date date,
    @to_date   date
)
RETURNS @report TABLE (
    zone_id             int,
    zone_name           varchar(50),
    number_of_orders    int,
    avg_order_total     decimal(10,2),
    platform_commission decimal(10,2)
)
AS
BEGIN
    -- any error: return the empty table
    IF @zone_id IS NULL OR @from_date IS NULL OR @to_date IS NULL
       OR @from_date > @to_date
        RETURN;

    INSERT INTO @report
    SELECT z.zone_id,
           z.zone_name,
           COUNT(o.order_id),
           AVG(o.total_amount),
           ISNULL(SUM(s.sales), 0) * 0.10
    FROM Zone z
    LEFT JOIN Orders o
           ON o.zone_id = z.zone_id
          AND o.status <> 'Cancelled'
          AND CAST(o.order_date AS date) BETWEEN @from_date AND @to_date
    LEFT JOIN (SELECT order_id, SUM(total_price) AS sales
               FROM SubOrder
               WHERE status <> 'Cancelled'
               GROUP BY order_id) s ON s.order_id = o.order_id
    WHERE z.zone_id = @zone_id
    GROUP BY z.zone_id, z.zone_name;

    RETURN;
END
GO

-- 4.4.n  Daily_Revenue_Report
CREATE FUNCTION Daily_Revenue_Report
(
    @report_date date
)
RETURNS @report TABLE (
    zone_name           varchar(50),
    business_type       varchar(20),
    number_of_suborders int,
    gross_sales         decimal(10,2),
    delivery_fees       decimal(10,2),
    platform_commission decimal(10,2)
)
AS
BEGIN
    -- any error: return the empty table
    IF @report_date IS NULL
        RETURN;

    INSERT INTO @report
    SELECT x.zone_name,
           x.business_type,
           COUNT(*),
           SUM(x.total_price),
           SUM(x.delivery_fee),
           SUM(x.total_price) * 0.10
    FROM (SELECT z.zone_id,
                 z.zone_name,
                 CASE
                     WHEN r.business_id  IS NOT NULL THEN 'Restaurant'
                     WHEN ph.business_id IS NOT NULL THEN 'Pharmacy'
                 END AS business_type,
                 s.total_price,
                 s.delivery_fee
          FROM SubOrder s
          JOIN Orders o            ON o.order_id = s.order_id
          JOIN Zone z              ON z.zone_id  = o.zone_id
          LEFT JOIN Restaurant r   ON r.business_id  = s.business_id
          LEFT JOIN Pharmacy ph    ON ph.business_id = s.business_id
          WHERE s.status <> 'Cancelled'
            AND CAST(o.order_date AS date) = @report_date) x
    GROUP BY x.zone_id, x.zone_name, x.business_type;

    RETURN;
END
GO
