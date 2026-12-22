# Milestone 3 — Website

**Ma3akOrder**: an ASP.NET Core 8 (Razor Pages) website on top of the marketplace database, with separate areas for customers, partners, riders and admins. Built by Team 65.

| Path | What it is |
|---|---|
| `LocalDelivery/Pages/` | One folder per user type: `Admin`, `Partner`, `Rider`, `Customer` |
| `LocalDelivery/Infrastructure/` | Database access, role checks, forms and messages |
| `Team_65.sql` | Our read-only helper views and functions (prefix `t65_`) |

The pages change data only by calling the stored procedures, and turn their return codes into messages for the user.

## Running it

You need SQL Server and the [.NET 8 SDK](https://dotnet.microsoft.com/download).

1. Create the database `LocalDeliveryMarketplace_Team_00` with every table, procedure, function and view of Milestone 2, then load data. We used the script and seed data supplied by the course. They are course material, so they are **not included here**.
2. Run `Team_65.sql`.
3. In `LocalDelivery`, set the server name in `appsettings.json`, or create `appsettings.Local.json` from the example file. The local file is git-ignored.
4. Run `dotnet run` in `LocalDelivery` and open the address it prints.
