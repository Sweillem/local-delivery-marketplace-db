using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Rider;

public class DeliveriesModel(IDb db) : RiderPage(db)
{
    public List<Row> Items { get; private set; }

    public string Next
    {
        get
        {
            var d = Items[0];
            return d.S("status") == "Picked Up"
                ? $"Deliver {d.S("business_name")}'s order to {d.S("customer_name")} at {d.S("address_description")}."
                : $"Go to {d.S("business_name")} and pick up the order of {d.S("customer_name")}.";
        }
    }

    // What is already on the vehicle comes first, then the delivery that has waited longest.
    private Task<List<Row>> Load() => Db.Query(
        """
        SELECT a.*, s.picked_up_at, s.delivered_at
        FROM dbo.My_Active_Deliveries(@id) a
        CROSS APPLY dbo.h_OrderSubOrders(a.order_id) s
        WHERE s.suborder_id = a.suborder_id
        ORDER BY CASE WHEN a.status = 'Picked Up' THEN 0 ELSE 1 END, a.assigned_at, a.delivery_id
        """, ("id", Uid));

    public async Task OnGetAsync() => Items = await Load();

    public Task<IActionResult> OnPostPickedAsync(int id) => Mark("Mark_Picked_Up", id, d => $"Picked up from {d.S("business_name")}. Now deliver it to {d.S("customer_name")}.");
    public Task<IActionResult> OnPostDeliveredAsync(int id) => Mark("Mark_Delivered", id, d => $"Delivered to {d.S("customer_name")}. Well done!");

    private async Task<IActionResult> Mark(string procedure, int id, Func<Row, string> done)
    {
        if ((await Load()).Find(d => d.I("delivery_id") == id) is not { } mine)
            Fail("This delivery is not one of your active deliveries any more: it was cancelled or already delivered. Choose one from the list.");
        else Report(procedure, await Db.Exec(procedure, ("delivery_id", id)), done(mine));
        return RedirectToPage();
    }
}
