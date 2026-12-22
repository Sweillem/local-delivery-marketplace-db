using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Customer;

public class OrderModel(IDb db) : CustomerPage(db)
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    public Row O { get; private set; }
    public List<Row> Parts { get; private set; }
    public List<Row> Etas { get; private set; }
    public List<Row> Items { get; private set; }
    public List<Row> Addresses { get; private set; }
    public Row Refund { get; private set; }

    /// <summary>The button is offered while nothing was picked up; Cancel_Order still decides.</summary>
    public bool CanCancel => O.S("status") == "Placed";
    public string RefundText => Refund is null || Refund.D("refundable") <= 0 ? "Nothing will be refunded, because nothing is left to refund."
        : Refund.S("method") == "Cash" ? $"The amount of {Ui.Money(Refund.D("refundable"))} will not be collected: it was to be paid in cash."
        : $"{Ui.Money(Refund.D("refundable"))} will be refunded to your wallet.";

    private IActionResult NotMine()
    {
        Fail("This order is not one of yours. Choose one from your orders.");
        return RedirectToPage("Orders");
    }
    private IActionResult Back() => RedirectToPage(new { id = Id });
    private Task<List<Row>> LoadParts() => Db.Query("SELECT * FROM dbo.h_OrderSubOrders(@o) ORDER BY suborder_id", ("o", Id));
    private Task<Row> LoadRefund() => Db.One("SELECT * FROM dbo.t65_RefundPreview(@o)", ("o", Id));

    public async Task<IActionResult> OnGetAsync()
    {
        O = await Db.One("SELECT * FROM dbo.My_Order_History(@id) WHERE order_id = @o", ("id", Uid), ("o", Id));
        if (O is null) return NotMine();
        Parts = await LoadParts();
        Etas = await Db.Query("SELECT * FROM dbo.t65_OrderEta(@o)", ("o", Id));
        Items = await Db.Query("SELECT * FROM dbo.t65_OrderItems(@o) ORDER BY product_name", ("o", Id));
        Addresses = await Db.Query("SELECT * FROM dbo.h_MyAddresses(@id) ORDER BY is_active DESC, address_id", ("id", Uid));
        Refund = await LoadRefund();
        return Page();
    }

    public async Task<IActionResult> OnPostCancelAsync()
    {
        if (!await OwnsOrder(Id)) return NotMine();
        if (!Confirmed()) return Back();
        Refund = await LoadRefund();
        var rc = await Db.Exec("Cancel_Order", ("order_id", Id));
        Report("Cancel_Order", rc, Refund is null || Refund.D("refundable") <= 0 ? $"Order #{Id} was cancelled."
            : Refund.S("method") == "Cash" ? $"Order #{Id} was cancelled. You do not have to pay anything."
            : $"Order #{Id} was cancelled and {Ui.Money(Refund.D("refundable"))} was refunded to your wallet.");
        return Back();
    }

    public async Task<IActionResult> OnPostReorderAsync(int? addressId)
    {
        if (!await OwnsOrder(Id)) return NotMine();
        var rc = await Db.Exec("Reorder", ("order_id", Id), ("address_id", addressId));
        return Report("Reorder", rc, "The available products of this order are in your new cart, and the chosen address is now active.") ? RedirectToPage("Cart") : Back();
    }

    public async Task<IActionResult> OnPostFeedbackAsync(int suborderId, string headline, string description, int? rating)
    {
        if (!await OwnsOrder(Id) || !(await LoadParts()).Exists(p => p.I("suborder_id") == suborderId)) return NotMine();
        if (TextFits("headline", headline, 100) && TextFits("details text", description, 500))
            Report("Submit_Feedback", await Db.Exec("Submit_Feedback", ("suborder_id", suborderId), ("headline", headline), ("description", description), ("rating", rating)), "Thank you, your feedback was sent.");
        return Back();
    }

    public async Task<IActionResult> OnPostRateAsync(int suborderId, int? rating)
    {
        if (!await OwnsOrder(Id) || !(await LoadParts()).Exists(p => p.I("suborder_id") == suborderId)) return NotMine();
        Report("Rate_Rider", await Db.Exec("Rate_Rider", ("suborder_id", suborderId), ("rider_rating", rating)), "Thank you, your rating was sent.");
        return Back();
    }
}
