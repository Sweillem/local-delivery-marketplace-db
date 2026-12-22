using LocalDelivery.Infrastructure;

namespace LocalDelivery.Pages.Customer;

public class IndexModel(IDb db) : CustomerPage(db)
{
    public List<Row> Parts { get; private set; } = [];
    public List<Row> Categories { get; private set; } = [];
    public List<Row> Stores { get; private set; } = [];
    public List<Row> Recommended { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Parts = await Db.Query(OrderSql.ActiveParts, ("id", Uid));
        if (!HasAddress) return;
        Categories = await Db.Query("SELECT category FROM dbo.t65_ProductCategories ORDER BY category");
        // The keyword % matches every name, so the search gives all active businesses of my zone.
        Stores = await Db.Query(BrowseModel.SearchSql, ("id", Uid), ("q", "%"));
        Recommended = await Db.Query("SELECT r.*, pb.business_id FROM dbo.Recommended_Products(@id) r JOIN dbo.t65_ProductBusiness pb ON pb.product_id = r.product_id", ("id", Uid));
    }
}

public static class OrderSql
{
    /// <summary>Every part of my orders that has not arrived yet, with its estimated arrival.</summary>
    public const string ActiveParts =
        """
        SELECT o.order_id, o.order_date, s.*, e.estimated_arrival, e.minutes_left, e.drive_minutes, e.pickup_wait
        FROM dbo.My_Order_History(@id) o
        CROSS APPLY dbo.h_OrderSubOrders(o.order_id) s
        CROSS APPLY dbo.t65_OrderEta(o.order_id) e
        WHERE e.suborder_id = s.suborder_id AND o.status IN ('Placed', 'In Progress')
        ORDER BY o.order_date DESC, s.suborder_id
        """;
}
