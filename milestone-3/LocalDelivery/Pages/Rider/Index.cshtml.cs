using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Rider;

public class IndexModel(IDb db) : RiderPage(db)
{
    public List<Row> Active { get; private set; }
    public Row Rating { get; private set; }

    public async Task OnGetAsync()
    {
        Active = await Db.Query("SELECT * FROM dbo.My_Active_Deliveries(@id)", ("id", Uid));
        Rating = await Db.One("SELECT * FROM dbo.My_Rating_Summary(@id)", ("id", Uid)) ?? new Row();
    }

    public async Task<IActionResult> OnPostAvailabilityAsync(bool on)
    {
        Report("Set_Rider_Availability", await Db.Exec("Set_Rider_Availability", ("rider_id", Uid), ("is_available", on)),
            on ? "You are available. New orders can be assigned to you." : "You are not available. No new order will be assigned to you.");
        return RedirectToPage();
    }
}
