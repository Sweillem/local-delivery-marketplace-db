using System.Text.RegularExpressions;
using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Partner;

public class IndexModel(IDb db) : PartnerPage(db)
{
    public Row Business { get; private set; }
    public List<Row> Phones { get; private set; } = [];
    public List<Row> Zones { get; private set; } = [];
    public BusinessForm F { get; private set; } = new();
    public string Error { get; private set; }

    private async Task Load()
    {
        Business = await MyBusiness();
        if (Business is null || Business.S("status") == "Rejected") Zones = await Db.Zones();
        else Phones = await Db.Query("SELECT phone FROM dbo.h_BusinessPhones(@b) ORDER BY phone", ("b", Business.I("business_id")));
    }

    public async Task OnGetAsync()
    {
        await Load();
        if (Business is { } b && b.S("status") == "Rejected")
            F = new BusinessForm
            {
                Name = b.S("business_name"), Description = b.S("description"), Website = b.S("link_website"), ZoneId = b.I("zone_id"),
                Opening = b.T("opening_hour"), Closing = b.T("closing_hour"), Minutes = b.I("expected_delivery_time"), Type = b.S("business_type"),
                Cuisine = b.S("cuisine_type"), FoodCategory = b.S("food_category"), PharmacyType = b.S("pharmacy_type"),
                Phone = (await Db.One("SELECT TOP 1 phone FROM dbo.h_BusinessPhones(@b)", ("b", b.I("business_id"))))?.S("phone"),
            };
    }

    public async Task<IActionResult> OnPostRegisterAsync([FromForm] BusinessForm f)
    {
        F = f;
        var restaurant = f.Type == "Restaurant";
        if (restaurant && string.IsNullOrWhiteSpace(f.Cuisine)) ModelState.AddModelError("Cuisine", "Enter the cuisine.");
        if (restaurant && string.IsNullOrWhiteSpace(f.FoodCategory)) ModelState.AddModelError("FoodCategory", "Enter the food category.");
        if (!restaurant && string.IsNullOrWhiteSpace(f.PharmacyType)) ModelState.AddModelError("PharmacyType", "Enter the pharmacy type.");
        if (!ModelState.IsValid) Error = "Correct the marked fields and try again.";
        else
        {
            var rc = await Db.Exec("Register_Business", ("partner_id", Uid), ("name", f.Name), ("description", f.Description), ("link_website", f.Website),
                ("zone_id", f.ZoneId), ("opening_hour", f.Opening), ("closing_hour", f.Closing), ("expected_delivery_time", f.Minutes), ("phone", f.Phone),
                ("business_type", f.Type), ("cuisine_type", restaurant ? f.Cuisine : null), ("food_category", restaurant ? f.FoodCategory : null),
                ("pharmacy_type", restaurant ? null : f.PharmacyType));
            if (rc == 0)
            {
                Ok($"{f.Name} was registered and is now waiting for approval.");
                return RedirectToPage();
            }
            Error = Messages.For("Register_Business", rc);
        }
        await Load();
        // The form is shown only without a business or after a rejection. When it was sent from an older tab,
        // the page has no form to put the error in, so the error is shown as a message at the top instead.
        if (Business is not null && Business.S("status") != "Rejected")
        {
            Fail(ModelState.IsValid ? Error : Messages.For("Register_Business", -2));
            return RedirectToPage();
        }
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateAsync(TimeSpan? opening, TimeSpan? closing, string website)
    {
        if (!FormValid()) return RedirectToPage();
        if (!new HourOfDayAttribute().IsValid(opening) || !new HourOfDayAttribute().IsValid(closing)) Fail("The hours must be between 00:00 and 23:59. Correct them and save again.");
        else if (TextFits("website", website, 255)) await Save(opening, closing, null, website, "Your hours and website were saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostPhoneAsync(string phone)
    {
        // Checked here too: a longer number would be cut to 11 digits on its way to the CHAR(11) parameter.
        if (!Regex.IsMatch(phone ?? "", "^[0-9]{11}$")) Fail(Messages.For("Update_Business_Info", -1));
        else await Save(null, null, phone, null, $"The phone number {phone} was added.");
        return RedirectToPage();
    }

    private async Task Save(TimeSpan? opening, TimeSpan? closing, string phone, string website, string done)
    {
        var business = await MyBusiness();
        if (business is null) { Fail("Register your business first."); return; }
        Report("Update_Business_Info", await Db.Exec("Update_Business_Info", ("business_id", business.I("business_id")),
            ("opening_hour", opening), ("closing_hour", closing), ("phone", phone), ("link_website", website)), done);
    }
}
