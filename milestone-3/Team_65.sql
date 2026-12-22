/* =====================================================================================
   Databases I, Winter 2026 - Milestone 3 - Team 65
   Our own helpers for the website pages. Run this file after the given database script
   and after seed_data.sql. It only adds read-only views and functions (prefix t65_),
   so it can be run more than once and never changes the Milestone 2 objects or the data.
   ===================================================================================== */
USE LocalDeliveryMarketplace_Team_00;
GO

-- Categories a customer can browse by (3.6.a)
CREATE OR ALTER VIEW t65_ProductCategories
AS
SELECT DISTINCT p.category
FROM Product p
INNER JOIN Business b ON b.business_id = p.business_id
WHERE p.is_available = 1 AND b.status = 'Active';
GO

-- The business of a product, so that a product in a list can link to its business page (3.6.b)
CREATE OR ALTER VIEW t65_ProductBusiness
AS
SELECT p.product_id, b.business_id, z.zone_name
FROM Product p
INNER JOIN Business b ON b.business_id = p.business_id
INNER JOIN Zone z ON z.zone_id = b.zone_id;
GO

-- What the business cards show: type, tag and the delivery fee of the zone (3.6.a)
CREATE OR ALTER VIEW t65_BusinessTags
AS
SELECT b.business_id,
       CASE WHEN r.business_id IS NOT NULL THEN 'Restaurant' ELSE 'Pharmacy' END AS business_type,
       ISNULL(r.food_category, ph.pharmacy_type) AS tag,
       r.cuisine_type,
       z.delivery_fee
FROM Business b
INNER JOIN Zone z ON z.zone_id = b.zone_id
LEFT JOIN Restaurant r ON r.business_id = b.business_id
LEFT JOIN Pharmacy ph ON ph.business_id = b.business_id;
GO

-- My favorite businesses: My_Favorites returns the products only (3.6.b)
CREATE OR ALTER FUNCTION t65_MyFavoriteBusinesses (@customer_id INT)
RETURNS TABLE
AS
RETURN
(
    SELECT b.business_id, b.name AS business_name, z.zone_name, b.status
    FROM Favorite_Business fb
    INNER JOIN Business b ON b.business_id = fb.business_id
    INNER JOIN Zone z ON z.zone_id = b.zone_id
    WHERE fb.customer_id = @customer_id
);
GO

-- The products of one order with the prices they were sold for (3.6.c)
CREATE OR ALTER FUNCTION t65_OrderItems (@order_id INT)
RETURNS TABLE
AS
RETURN
(
    SELECT p.business_id, p.product_id, p.name AS product_name,
           ci.quantity, ci.notes, ci.unit_price,
           ci.quantity * ci.unit_price AS line_total
    FROM Orders o
    INNER JOIN CartItem ci ON ci.cart_id = o.cart_id
    INNER JOIN Product p ON p.product_id = ci.product_id
    WHERE o.order_id = @order_id
);
GO

-- What a cancellation would give back, shown before the customer confirms (3.6.d)
CREATE OR ALTER FUNCTION t65_RefundPreview (@order_id INT)
RETURNS TABLE
AS
RETURN
(
    SELECT p.method, p.amount - p.refunded_amount AS refundable
    FROM Payment p
    WHERE p.order_id = @order_id
);
GO

-- Comments left for a business (3.4.d)
CREATE OR ALTER FUNCTION t65_BusinessFeedback (@business_id INT)
RETURNS TABLE
AS
RETURN
(
    SELECT f.feedback_id, f.headline, f.description, f.rating, f.feedback_date
    FROM Feedback f
    INNER JOIN SubOrder s ON s.suborder_id = f.suborder_id
    WHERE s.business_id = @business_id
);
GO

-- Days that have orders, offered as shortcuts on the revenue page (3.3.d)
CREATE OR ALTER VIEW t65_OrderDays
AS
SELECT CAST(order_date AS DATE) AS order_day, COUNT(*) AS number_of_orders
FROM Orders
GROUP BY CAST(order_date AS DATE);
GO

-- Estimated arrival of every part of an order that is still on its way (3.6.c)
--   Picked up : pick-up time + the real delivery time of the zone (ZoneDeliveryPerformance).
--   Otherwise : assigned time + the average of (a) the expected delivery time the business
--               promises and (b) the real history: the pick-up wait of the business + the
--               real delivery time of the zone.
-- A zone average above 3 times the promise, or a pick-up wait above 3 hours, comes from a
-- delivery that was closed days late. It would ruin the prediction, so it is ignored.
CREATE OR ALTER FUNCTION t65_OrderEta (@order_id INT)
RETURNS TABLE
AS
RETURN
(
    SELECT x.suborder_id, x.expected_delivery_time, x.drive_minutes, x.pickup_wait,
           e.estimated_arrival,
           DATEDIFF(MINUTE, GETDATE(), e.estimated_arrival) AS minutes_left
    FROM (SELECT s.suborder_id, s.status, s.picked_up_at, s.expected_delivery_time,
                 ISNULL(s.assigned_at, o.order_date) AS started_at,
                 CAST(CASE WHEN z.avg_tracking_time IS NULL
                             OR z.avg_tracking_time > 3 * s.expected_delivery_time
                           THEN s.expected_delivery_time
                           ELSE z.avg_tracking_time END AS INT) AS drive_minutes,
                 (SELECT AVG(DATEDIFF(MINUTE, d.assigned_at, d.picked_up_at))
                  FROM Delivery d
                  INNER JOIN SubOrder so ON so.suborder_id = d.suborder_id
                  WHERE so.business_id = s.business_id
                    AND d.picked_up_at IS NOT NULL
                    AND DATEDIFF(MINUTE, d.assigned_at, d.picked_up_at) BETWEEN 0 AND 180) AS pickup_wait
          FROM dbo.h_OrderSubOrders(@order_id) s
          INNER JOIN Orders o ON o.order_id = @order_id
          INNER JOIN ZoneDeliveryPerformance z ON z.zone_id = o.zone_id
          WHERE s.status IN ('Placed', 'Assigned', 'Picked Up')) x
    CROSS APPLY (SELECT CASE
                     WHEN x.status = 'Picked Up'
                         THEN DATEADD(MINUTE, x.drive_minutes, x.picked_up_at)
                     ELSE DATEADD(MINUTE,
                              COALESCE((x.expected_delivery_time + x.pickup_wait + x.drive_minutes) / 2,
                                       x.expected_delivery_time),
                              x.started_at)
                 END AS estimated_arrival) e
);
GO
