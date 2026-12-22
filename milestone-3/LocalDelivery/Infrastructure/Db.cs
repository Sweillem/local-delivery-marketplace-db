using System.Data;
using Microsoft.Data.SqlClient;

namespace LocalDelivery.Infrastructure;

/// <summary>One result row. Column names are the ones of the Milestone 2 views and functions.</summary>
public class Row : Dictionary<string, object>
{
    public Row() : base(StringComparer.OrdinalIgnoreCase) { }
    public bool Null(string c) => !TryGetValue(c, out var v) || v is null || v is DBNull;
    public string S(string c) => Null(c) ? "" : Convert.ToString(this[c]).Trim();
    public int I(string c) => Null(c) ? 0 : Convert.ToInt32(this[c]);
    public decimal D(string c) => Null(c) ? 0m : Convert.ToDecimal(this[c]);
    public bool B(string c) => !Null(c) && Convert.ToBoolean(this[c]);
    public DateTime Dt(string c) => Null(c) ? default : Convert.ToDateTime(this[c]);
    public TimeSpan T(string c) => Null(c) ? default : (TimeSpan)this[c];
}

/// <summary>The database could not be reached or an object is missing: shown on the friendly error page.</summary>
public class DatabaseUnavailableException(Exception inner) : Exception("The database is not available.", inner);

public interface IDb
{
    /// <summary>Runs a Milestone 2 procedure and gives its return code (Table 3.1).</summary>
    Task<int> Exec(string procedure, params (string Name, object Value)[] args);
    Task<List<Row>> Query(string sql, params (string Name, object Value)[] args);
}

public static class DbExtensions
{
    public static async Task<Row> One(this IDb db, string sql, params (string, object)[] args) =>
        (await db.Query(sql, args)).FirstOrDefault();

    /// <summary>The query must name its single column "value".</summary>
    public static async Task<object> Value(this IDb db, string sql, params (string, object)[] args)
    {
        var row = await db.One(sql, args);
        return row is null || row.Null("value") ? null : row["value"];
    }

    public static Task<List<Row>> Zones(this IDb db) =>
        db.Query("SELECT zone_id, zone_name, delivery_fee FROM dbo.h_ZoneList ORDER BY zone_name");
}

public class SqlDb(IConfiguration config) : IDb
{
    private readonly string _cs = config.GetConnectionString("Default");

    private static void Bind(SqlCommand cmd, (string Name, object Value)[] args)
    {
        foreach (var (name, value) in args)
        {
            // Empty optional fields are stored as NULL, like a parameter that was not given.
            var v = value is string s && string.IsNullOrWhiteSpace(s) ? null : value;
            cmd.Parameters.AddWithValue("@" + name, v ?? DBNull.Value);
        }
    }

    public async Task<int> Exec(string procedure, params (string Name, object Value)[] args)
    {
        try
        {
            await using var con = new SqlConnection(_cs);
            await con.OpenAsync();
            await using var cmd = new SqlCommand("dbo." + procedure, con) { CommandType = CommandType.StoredProcedure };
            Bind(cmd, args);
            var rc = cmd.Parameters.Add("@rc__", SqlDbType.Int);
            rc.Direction = ParameterDirection.ReturnValue;
            await cmd.ExecuteNonQueryAsync();
            return (int)rc.Value;
        }
        catch (SqlException e) when (e.Number is 2627 or 2601) { return -2; }        // key already used
        catch (SqlException e) when (e.Number is 547 or 8115 or 8152 or 2628 or 515 or 8114) { return -1; } // value not accepted
        catch (SqlException e) { throw new DatabaseUnavailableException(e); }
        // A date or time that SQL Server cannot store at all (SqlTypeException is a subclass of neither).
        catch (Exception e) when (e is System.Data.SqlTypes.SqlTypeException or OverflowException) { return -1; }
        catch (InvalidOperationException e) { throw new DatabaseUnavailableException(e); }
    }

    public async Task<List<Row>> Query(string sql, params (string Name, object Value)[] args)
    {
        try
        {
            await using var con = new SqlConnection(_cs);
            await con.OpenAsync();
            await using var cmd = new SqlCommand(sql, con);
            Bind(cmd, args);
            var rows = new List<Row>();
            await using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                var row = new Row();
                for (var i = 0; i < rd.FieldCount; i++)
                    row[rd.GetName(i)] = rd.IsDBNull(i) ? null : rd.GetValue(i);
                rows.Add(row);
            }
            return rows;
        }
        catch (SqlException e) { throw new DatabaseUnavailableException(e); }
        catch (InvalidOperationException e) { throw new DatabaseUnavailableException(e); }
    }
}
