using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Customer;

public class CheckoutModel(IDb db) : CustomerPage(db)
{
    public List<Row> Items { get; private set; } = [];
    public List<Row> Vouchers { get; private set; } = [];
    public List<Row> Cards { get; private set; } = [];
    public List<string> Problems { get; } = [];
    public Row Voucher { get; private set; }
    public string Method { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal ZoneFee { get; private set; }
    public decimal Discount { get; private set; }
    public int Businesses { get; private set; }
    public decimal Fees => Businesses * ZoneFee;
    public decimal Total => Subtotal + Fees - Discount;

    /// <summary>Builds the bill that is shown before confirming.</summary>
    private async Task Load(int cart, int? voucher)
    {
        Items = await Db.Query("SELECT * FROM dbo.h_CartItems(@c) ORDER BY business_name, product_name", ("c", cart));
        Vouchers = await Db.Query("SELECT * FROM dbo.h_MyVouchers(@id) ORDER BY expiry_date", ("id", Uid));
        Cards = await Db.Query("SELECT * FROM dbo.h_MyCards(@id)", ("id", Uid));
        Voucher = Vouchers.Find(v => v.I("voucher_id") == voucher);
        Subtotal = Items.Sum(i => i.D("line_total"));
        Businesses = Items.Select(i => i.I("business_id")).Distinct().Count();
        ZoneFee = (await Db.Zones()).Find(z => z.I("zone_id") == Me.I("active_zone_id"))?.D("delivery_fee") ?? 0;
        if (Voucher is not null)
            Discount = Convert.ToDecimal(await Db.Value("SELECT dbo.Calculate_Voucher_Discount(@v, @s) AS value", ("v", Voucher.I("voucher_id")), ("s", Subtotal)) ?? 0m);

        // What would stop the checkout, in the customer's words. Checkout_Cart still decides.
        foreach (var i in Items.Where(i => !i.B("is_available")))
            Problems.Add($"{i.S("product_name")} is not available any more. Remove it from your cart.");
        foreach (var id in Items.Select(i => i.I("business_id")).Distinct())
        {
            var b = await Db.One("SELECT * FROM dbo.h_BusinessDetails(@b)", ("b", id));
            if (b is null) continue;
            var name = b.S("business_name");
            if (b.S("status") != "Active") Problems.Add($"{name} does not take orders right now. Remove its products from your cart.");
            else if (b.S("zone_name") != Me.S("active_zone")) Problems.Add($"{name} does not deliver to your active address. Change your active address or remove its products.");
            else if (!b.B("is_open_now")) Problems.Add($"{name} is closed now (open {Ui.Hours(b)}). Check out during its opening hours or remove its products.");
        }
    }

    public async Task<IActionResult> OnGetAsync(int? voucher, string method)
    {
        Method = method;
        if (await MyCart() is not { } cart) { Fail("You have no cart for your active address. Create one first."); return RedirectToPage("Cart"); }
        await Load(cart, voucher);
        if (Items.Count == 0) { Fail(Messages.For("Checkout_Cart", -9)); return RedirectToPage("Cart"); }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? voucher, string method, int? cardId, decimal shownTotal)
    {
        IActionResult Again() => RedirectToPage(new { voucher, method });

        if (!FormValid()) return Again();
        if (await MyCart() is not { } cart) { Fail("You have no cart for your active address. Create one first."); return RedirectToPage("Cart"); }
        await Load(cart, voucher);
        if (voucher is not null && Voucher is null) { Fail("This voucher cannot be used any more. Choose another one or continue without a voucher."); return Again(); }
        if (Total != shownTotal) { Fail("A price, fee or product changed while you were here. Check the new total, then confirm again."); return Again(); }

        var rc = await Db.Exec("Checkout_Cart", ("cart_id", cart), ("voucher_id", voucher), ("payment_method", method), ("card_id", method == "Card" ? cardId : null));
        if (rc == 0)
        {
            var order = await Db.One("SELECT TOP 1 order_id, total_amount FROM dbo.My_Order_History(@id) ORDER BY order_id DESC", ("id", Uid));
            Ok($"Order #{order.I("order_id")} is placed for {Ui.Money(order.D("total_amount"))}. Follow it here.");
            return RedirectToPage("Order", new { id = order.I("order_id") });
        }
        Fail(rc switch
        {
            -4 or -5 when Problems.Count > 0 => string.Join(" ", Problems),
            -7 when method == "Wallet" => $"Your wallet balance is not enough: you have {Ui.Money(Me.D("wallet_balance"))} and need {Ui.Money(Total)}. Choose Cash or Card.",
            -7 => "This card cannot be used. Choose a saved card that has not expired, or pay with Cash or Wallet.",
            _ => Messages.For("Checkout_Cart", rc),
        });
        return rc == -9 ? RedirectToPage("Cart") : Again();
    }
}
