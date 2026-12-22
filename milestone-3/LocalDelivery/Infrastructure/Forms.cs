using System.ComponentModel.DataAnnotations;

namespace LocalDelivery.Infrastructure;

[AttributeUsage(AttributeTargets.Property)]
public class NotFutureAttribute() : ValidationAttribute("The birth date must be in the past and not before 1900.")
{
    public override bool IsValid(object v) => v is null || ((DateTime)v <= DateTime.Today && ((DateTime)v).Year >= 1900);
}

[AttributeUsage(AttributeTargets.Property)]
public class NotPastAttribute(string message) : ValidationAttribute(message)
{
    public override bool IsValid(object v) => v is null || (DateTime)v >= DateTime.Today;
}

/// <summary>The text columns of the given database are VARCHAR: other letters would be stored as question marks.</summary>
[AttributeUsage(AttributeTargets.Property)]
public class LatinAttribute() : ValidationAttribute("Use English letters, digits and common symbols only.")
{
    public override bool IsValid(object v) => v is not string s || s.All(Storable);

    /// <summary>Latin letters and the typographic signs that phones insert.</summary>
    public static bool Storable(char c) => c < 256 || "–—‘’“”…€•".Contains(c);
}

[AttributeUsage(AttributeTargets.Property)]
public class HourOfDayAttribute() : ValidationAttribute("The hour must be between 00:00 and 23:59.")
{
    public override bool IsValid(object v) => v is null || ((TimeSpan)v >= TimeSpan.Zero && (TimeSpan)v < TimeSpan.FromDays(1));
}

public class AccountForm
{
    [Required(ErrorMessage = "Enter the first name."), StringLength(30, ErrorMessage = "The first name has at most 30 characters."), Latin] public string FirstName { get; set; }
    [StringLength(30, ErrorMessage = "The middle name has at most 30 characters."), Latin] public string MiddleName { get; set; }
    [Required(ErrorMessage = "Enter the last name."), StringLength(30, ErrorMessage = "The last name has at most 30 characters."), Latin] public string LastName { get; set; }
    [Required(ErrorMessage = "Choose a username."), StringLength(30, ErrorMessage = "The username has at most 30 characters."), Latin] public string Username { get; set; }
    [Required(ErrorMessage = "Choose a password."), StringLength(30, ErrorMessage = "The password has at most 30 characters."), Latin] public string Password { get; set; }
    [Required(ErrorMessage = "Enter the email."), EmailAddress(ErrorMessage = "The email is not valid, for example name@mail.com."), StringLength(100, ErrorMessage = "The email has at most 100 characters."), Latin] public string Email { get; set; }
    [RegularExpression("[0-9]{11}", ErrorMessage = "The phone number must have exactly 11 digits.")] public string Phone { get; set; }
    [NotFuture] public DateTime? Dob { get; set; }

    public (string, object)[] Args() =>
    [
        ("first_name", FirstName), ("middle_name", MiddleName), ("last_name", LastName), ("username", Username?.Trim()),
        ("password", Password), ("email", Email), ("phone", Phone), ("dob", Dob),
    ];
}

public class RegisterForm : AccountForm
{
    // Riders only
    [StringLength(30, ErrorMessage = "The vehicle type has at most 30 characters."), Latin] public string VehicleType { get; set; }
    [StringLength(15, ErrorMessage = "The plate number has at most 15 characters."), Latin] public string PlateNo { get; set; }
    [StringLength(20, ErrorMessage = "The license number has at most 20 characters."), Latin] public string LicenseNo { get; set; }
    public int? ZoneId { get; set; }
}

public class AdminForm : AccountForm
{
    [Required(ErrorMessage = "Choose a role.")] public string Role { get; set; } = "Zone Admin";
    public int? ZoneId { get; set; }
}

public class VoucherForm
{
    [Required(ErrorMessage = "Choose a customer.")] public int? CustomerId { get; set; }
    [Required(ErrorMessage = "Enter a promo code."), StringLength(30, ErrorMessage = "The promo code has at most 30 characters."), Latin] public string PromoCode { get; set; }
    public bool IsPercentage { get; set; }
    [Required(ErrorMessage = "Enter an amount."), Range(0.01, 99999999, ErrorMessage = "The amount must be above 0.")] public decimal? Amount { get; set; }
    [Required(ErrorMessage = "Choose an expiry date."), NotPast("The expiry date cannot be in the past.")] public DateTime? Expiry { get; set; }
}

public class BusinessForm
{
    [Required(ErrorMessage = "Enter the business name."), StringLength(100, ErrorMessage = "The name has at most 100 characters."), Latin] public string Name { get; set; }
    [StringLength(255, ErrorMessage = "The description has at most 255 characters."), Latin] public string Description { get; set; }
    [StringLength(255, ErrorMessage = "The website has at most 255 characters."), Latin] public string Website { get; set; }
    [Required(ErrorMessage = "Choose a zone.")] public int? ZoneId { get; set; }
    [Required(ErrorMessage = "Enter the opening hour."), HourOfDay] public TimeSpan? Opening { get; set; }
    [Required(ErrorMessage = "Enter the closing hour."), HourOfDay] public TimeSpan? Closing { get; set; }
    [Required(ErrorMessage = "Enter the expected delivery time."), Range(1, 1440, ErrorMessage = "The expected delivery time is 1 to 1440 minutes.")] public int? Minutes { get; set; }
    [RegularExpression("[0-9]{11}", ErrorMessage = "The phone number must have exactly 11 digits.")] public string Phone { get; set; }
    [Required(ErrorMessage = "Choose Restaurant or Pharmacy.")] public string Type { get; set; } = "Restaurant";
    [StringLength(50, ErrorMessage = "The cuisine has at most 50 characters."), Latin] public string Cuisine { get; set; }
    [StringLength(50, ErrorMessage = "The food category has at most 50 characters."), Latin] public string FoodCategory { get; set; }
    [StringLength(50, ErrorMessage = "The pharmacy type has at most 50 characters."), Latin] public string PharmacyType { get; set; }
}

public class ProductForm
{
    public int? Id { get; set; }
    [Required(ErrorMessage = "Enter the product name."), StringLength(100, ErrorMessage = "The name has at most 100 characters."), Latin] public string Name { get; set; }
    [StringLength(255, ErrorMessage = "The description has at most 255 characters."), Latin] public string Description { get; set; }
    [Required(ErrorMessage = "Enter the category."), StringLength(50, ErrorMessage = "The category has at most 50 characters."), Latin] public string Category { get; set; }
    [Required(ErrorMessage = "Enter the price."), Range(0.01, 99999999, ErrorMessage = "The price must be above 0.")] public decimal? Price { get; set; }
    public bool Available { get; set; } = true;
}

public class CardForm
{
    [Required(ErrorMessage = "Enter the card number."), RegularExpression("[0-9]{16}", ErrorMessage = "The card number must have exactly 16 digits.")] public string Number { get; set; }
    [Required(ErrorMessage = "Enter the name on the card."), StringLength(100, ErrorMessage = "The name has at most 100 characters."), Latin] public string Holder { get; set; }
    [Required(ErrorMessage = "Choose the expiry date."), NotPast("The card has expired. Enter a card that is still valid.")] public DateTime? Expiry { get; set; }
}
