using LocalDelivery.Infrastructure;

namespace LocalDelivery.Pages.Customer;

public class OrdersModel(IDb db) : CustomerPage(db)
{
    public List<Row> Items { get; private set; }
    public List<Row> Parts { get; private set; }
    public bool IsActive(Row o) => o.S("status") is "Placed" or "In Progress";

    public async Task OnGetAsync()
    {
        Items = await Db.Query("SELECT * FROM dbo.My_Order_History(@id) ORDER BY order_date DESC, order_id DESC", ("id", Uid));
        Parts = await Db.Query(OrderSql.ActiveParts, ("id", Uid));
    }
}
