namespace LocalDelivery.Infrastructure;

/// <summary>
/// Turns the return code of a procedure into a message: what went wrong and how to fix it (3.1.a).
/// A code that a procedure has no own text for falls back to the general text of Table 3.1.
/// </summary>
public static class Messages
{
    private static readonly Dictionary<int, string> General = new()
    {
        [-1] = "Some of the values are missing or not valid. Check the form and try again.",
        [-2] = "This already exists. Choose a different value.",
        [-3] = "You are not allowed to do this with your account. Ask an administrator if you think you should be.",
        [-4] = "This cannot be done at the current status. Refresh the page to see the latest status.",
        [-5] = "The zones do not match. Choose something in the same zone.",
        [-6] = "This is over the limit. Lower the quantity and try again.",
        [-7] = "The payment cannot be made. Choose another payment method.",
        [-8] = "No rider is available right now. Try again in a few minutes.",
        [-9] = "There is nothing to process here. Add something first.",
    };

    private const string AccountInvalid = "Some details are missing or not valid. Fill in your name, username, password and email, use an 11-digit phone number and a birth date in the past.";
    private const string AccountTaken = "This username or email is already registered. Choose another one, or log in if it is yours.";

    private static readonly Dictionary<string, Dictionary<int, string>> Own = new()
    {
        ["Customer_Register"] = new() { [-1] = AccountInvalid, [-2] = AccountTaken },
        ["Partner_Register"] = new() { [-1] = AccountInvalid, [-2] = AccountTaken },
        ["Rider_Register"] = new()
        {
            [-1] = AccountInvalid + " Riders also need a vehicle, plate number, license number and zone.",
            [-2] = "This username, email, plate number or license number is already registered. Change the one that is taken, or log in if the account is yours.",
        },
        ["Create_Admin"] = new()
        {
            [-1] = AccountInvalid + " A Zone Admin needs a zone; a Super Admin must not have one.",
            [-2] = "This username or email is already in use. Choose another one.",
            [-3] = "Only a Super Admin can create admins. Ask a Super Admin to do it.",
        },
        ["Approve_Business"] = new()
        {
            [-1] = "This business no longer exists. Refresh the list.",
            [-3] = "This business is outside your zone. Ask its Zone Admin or a Super Admin to approve it.",
            [-4] = "This business is no longer pending, someone has already decided on it. Refresh the list.",
        },
        ["Reject_Business"] = new()
        {
            [-1] = "This business no longer exists. Refresh the list.",
            [-3] = "This business is outside your zone. Ask its Zone Admin or a Super Admin to reject it.",
            [-4] = "This business is no longer pending, someone has already decided on it. Refresh the list.",
        },
        ["Suspend_Business"] = new()
        {
            [-1] = "A reason is needed to suspend a business. Write the reason and try again.",
            [-3] = "This business is outside your zone. Ask its Zone Admin or a Super Admin to suspend it.",
            [-4] = "Only an Active business can be suspended. Refresh the list to see its current status.",
        },
        ["Reinstate_Business"] = new()
        {
            [-1] = "This business no longer exists. Refresh the list.",
            [-3] = "Only a Super Admin can reinstate a business. Ask a Super Admin to do it.",
            [-4] = "Only a Suspended business can be reinstated. Refresh the list to see its current status.",
        },
        ["Assign_Admin_Zone"] = new()
        {
            [-1] = "Choose a Zone Admin and an existing zone. Super Admins cannot be assigned to a zone.",
            [-3] = "Only a Super Admin can assign zones. Ask a Super Admin to do it.",
        },
        ["Issue_Voucher"] = new()
        {
            [-1] = "The voucher is not valid. Use a promo code, an amount above 0 (1 to 100 for a percentage) and an expiry date from today on.",
            [-2] = "This promo code already exists. Choose another code.",
            [-3] = "This customer is blacklisted, so no voucher can be issued. Lift the blacklist first or choose another customer.",
        },
        ["Blacklist_Customer"] = new()
        {
            [-1] = "A customer and a reason are needed. Choose the customer, write the reason and try again.",
            [-3] = "This customer has no address in your zone. Ask an admin of the customer's zone or a Super Admin.",
            [-4] = "This customer is already blacklisted. Nothing was changed.",
        },
        ["Lift_Customer_Blacklist"] = new()
        {
            [-3] = "Only the admin who set this blacklist can lift it. Ask that admin.",
            [-4] = "This customer is not blacklisted any more. Refresh the list.",
        },
        ["Create_Zone"] = new()
        {
            [-1] = "Enter a zone name and a delivery fee of 0 or more.",
            [-2] = "A zone with this name already exists. Choose another name.",
            [-3] = "Only a Super Admin can create zones. Ask a Super Admin to do it.",
        },
        ["Update_Zone_Fee"] = new()
        {
            [-1] = "Enter a delivery fee of 0 or more for an existing zone.",
            [-3] = "Only a Super Admin can change a zone's fee. Ask a Super Admin to do it.",
        },
        ["Register_Business"] = new()
        {
            [-1] = "Some business details are missing or not valid. A restaurant needs a cuisine and a food category, a pharmacy needs its type; the delivery time must be above 0 and the phone has 11 digits.",
            [-2] = "You already have a business. You can register again only if it was rejected.",
            [-3] = "Only partners can register a business. Log in with your partner account.",
        },
        ["Update_Business_Info"] = new()
        {
            [-1] = "The phone number must have exactly 11 digits. Correct it and save again.",
            [-2] = "This phone number is already saved for your business. Enter a different one.",
        },
        ["Upsert_Product"] = new()
        {
            [-1] = "The product is not valid. Enter a name, a category and a price above 0. The new price must also be at least double the current discount: lower the discount first if needed.",
            [-3] = "This product belongs to another business. Choose one of your own products.",
            [-4] = "Your business is suspended, so products cannot be added or edited. Contact the administration to be reinstated.",
        },
        ["Toggle_Product_Status"] = new()
        {
            [-1] = "This product no longer exists. Refresh the list.",
            [-4] = "Your business is suspended, so products cannot be reactivated. Contact the administration to be reinstated.",
        },
        ["Set_Product_Promotion"] = new() { [-1] = "The discount must be between 0 and 50% of the price. Enter a smaller amount." },
        ["Set_Rider_Availability"] = new() { [-3] = "Only riders can change availability. Log in with your rider account." },
        ["Mark_Picked_Up"] = new()
        {
            [-1] = "This delivery no longer exists. Refresh the list.",
            [-4] = "This delivery is not waiting for pick-up: it was cancelled or already picked up. Refresh the list.",
        },
        ["Mark_Delivered"] = new()
        {
            [-1] = "This delivery no longer exists. Refresh the list.",
            [-4] = "Mark the delivery as picked up before you mark it as delivered.",
        },
        ["Add_Customer_Address"] = new() { [-1] = "Enter the address and choose its zone." },
        ["Update_Delete_Customer_Address:Update"] = new()
        {
            [-1] = "Enter the address and choose its zone.",
            [-3] = "This address belongs to another account. Choose one of your own addresses.",
            [-4] = "An order to this address is still on its way. Wait until it is delivered, or add a new address instead.",
        },
        ["Update_Delete_Customer_Address:Delete"] = new()
        {
            [-1] = "This address no longer exists. Refresh the list.",
            [-3] = "This address belongs to another account. Choose one of your own addresses.",
            [-4] = "This address was already used by a cart or an order, so it must stay in your history. You can make another address active instead.",
        },
        ["Change_Active_Address"] = new() { [-3] = "This address is not one of yours. Choose one from your list." },
        ["Add_Card"] = new()
        {
            [-3] = "Only customers can save cards. Log in with your customer account.",
            [-1] = "The card is not valid. Enter 16 digits, the holder's name and an expiry date that has not passed.",
            [-2] = "You already saved this card. Use it at checkout or add a different one.",
        },
        ["Create_Cart"] = new()
        {
            [-1] = "You have no active address. Add an address first, then create a cart.",
            [-2] = "You already have a cart for your active address. Open it to continue.",
            [-3] = "Your account is blacklisted, so you cannot create a cart. Contact support.",
        },
        ["Add_To_Cart"] = new()
        {
            [-1] = "Enter a quantity of at least 1. If the product is gone, choose another one.",
            [-4] = "This product is not available right now, or the cart is not for your active address. Choose another product or check your active address.",
            [-5] = "This business does not deliver to your active address. Change your active address or choose another business.",
            [-6] = "You can order at most 10 of one product, counting what is already in your cart. Lower the quantity.",
        },
        ["Remove_From_Cart"] = new()
        {
            [-1] = "This product is not in your cart any more. Refresh the page.",
            [-4] = "This cart is not the one of your active address. Change your active address back to edit it.",
        },
        ["Checkout_Cart"] = new()
        {
            [-1] = "Choose how you want to pay, and a voucher that has not expired.",
            [-3] = "Your account is blacklisted, so you cannot check out. Contact support.",
            [-4] = "Something in your cart cannot be ordered right now. Check the availability of the products and the opening hours.",
            [-5] = "A business in your cart does not deliver to your active address. Change your active address or remove its products.",
            [-8] = "No rider is available in your zone right now. Try again in a few minutes.",
            [-9] = "Your cart is empty. Add products before checking out.",
        },
        ["Cancel_Order"] = new()
        {
            [-1] = "This order no longer exists. Go back to your orders.",
            [-4] = "This order cannot be cancelled because a part of it was already picked up, or it is cancelled already.",
        },
        ["Reorder"] = new()
        {
            [-1] = "This order no longer exists. Go back to your orders.",
            [-2] = "This address already has an open cart. Check it out or choose another address.",
            [-3] = "You cannot reorder to this address, or your account is blacklisted. Choose one of your own addresses or contact support.",
            [-5] = "This address is in another zone than the order. Choose an address in the same zone.",
            [-9] = "None of the products of this order can be ordered any more. Browse for something new.",
        },
        ["Submit_Feedback"] = new()
        {
            [-1] = "Write a headline and choose 1 to 5 stars.",
            [-2] = "You already left feedback for this part of the order. Thank you!",
            [-4] = "You can leave feedback only after this part is delivered. Come back when it has arrived.",
        },
        ["Rate_Rider"] = new()
        {
            [-1] = "Choose 1 to 5 stars for the rider.",
            [-2] = "You already rated this rider for this part. Thank you!",
            [-4] = "You can rate the rider only after this part is delivered. Come back when it has arrived.",
        },
        ["Toggle_Favorite"] = new() { [-3] = "Only customers have favorites. Log in with your customer account.", [-1] = "This item no longer exists, so it cannot be a favorite. Refresh the page." },
    };

    public static string For(string action, int code) =>
        Own.TryGetValue(action, out var own) && own.TryGetValue(code, out var text) ? text
        : General.TryGetValue(code, out text) ? text
        : "The action could not be completed. Refresh the page and try again.";
}
