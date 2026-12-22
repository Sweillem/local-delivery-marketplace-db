using System.Globalization;
using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection.Extensions;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);
// Your own connection string. Keep this file out of the submission, it holds a password.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true);

builder.Services.TryAddSingleton<IDb, SqlDb>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = "/Index";
    o.AccessDeniedPath = "/Denied";
    o.Cookie.Name = "ma3akorder.session";
    o.Events.OnRedirectToLogin = c => { c.Response.Redirect("/?signin=1"); return Task.CompletedTask; };
});
builder.Services.AddAuthorization(o =>
{
    foreach (var role in new[] { "Admin", "Partner", "Rider", "Customer" })
        o.AddPolicy(role, p => p.RequireRole(role));
});
builder.Services.AddRazorPages(o =>
{
    foreach (var role in new[] { "Admin", "Partner", "Rider", "Customer" })
        o.Conventions.AuthorizeFolder("/" + role, role);
}).AddMvcOptions(o =>
{
    o.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "A required value is missing.");
    o.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((v, _) => $"“{v}” is not a valid value. Check numbers and dates.");
    o.ModelBindingMessageProvider.SetNonPropertyAttemptedValueIsInvalidAccessor(v => $"“{v}” is not a valid value. Check numbers and dates.");
    o.ModelBindingMessageProvider.SetValueIsInvalidAccessor(v => $"“{v}” is not a valid value. Check numbers and dates.");
    o.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(n => "Enter a number.");
});

var app = builder.Build();

app.UseExceptionHandler("/Error");
app.UseStatusCodePagesWithReExecute("/Error", "?status={0}");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
// Signed-in pages must not be reopened from the browser history after logging out.
app.Use(async (c, next) => { c.Response.Headers.CacheControl = "no-store"; await next(); });
app.MapRazorPages();
app.Run();

public partial class Program;
