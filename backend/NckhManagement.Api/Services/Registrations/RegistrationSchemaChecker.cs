using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;

namespace NckhManagement.Api.Services.Registrations;

/// <summary>
/// Read-only database readiness check for the Registration workflow.
/// It intentionally never creates tables or applies migrations.
/// </summary>
public sealed class RegistrationSchemaChecker(AppDbContext db)
{
    private const string MissingTablesQuery = """
        SELECT required.table_name
        FROM (VALUES
            ('nguoidung'), ('dotdangky'), ('cauhinhdot'),
            ('mocthoigian'), ('tieuchirubric'), ('camdangky'),
            ('nghiemthu'), ('detai'), ('nhatkyhethong'), ('thongbao')
        ) AS required(table_name)
        WHERE to_regclass(required.table_name) IS NULL
        ORDER BY required.table_name
        """;

    public async Task<IReadOnlyList<string>> MissingTablesAsync(CancellationToken ct)
    {
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            await using DbCommand command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = MissingTablesQuery;
            var missing = new List<string>();
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                missing.Add(reader.GetString(0));
            return missing;
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
