using Npgsql;

namespace NckhManagement.Api.Helpers;

public static class ConnectionStringBuilder
{
    // Ưu tiên ConnectionStrings:DefaultConnection; nếu trống thì ghép từ biến môi trường (.env).
    public static string Resolve(IConfiguration configuration)
    {
        var explicitValue = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(explicitValue))
            return explicitValue;

        return new NpgsqlConnectionStringBuilder
        {
            Host = Required(configuration, "DB_HOST"),
            Port = int.Parse(Required(configuration, "POSTGRES_PORT")),
            Database = Required(configuration, "POSTGRES_DB"),
            Username = Required(configuration, "POSTGRES_USER"),
            Password = Required(configuration, "POSTGRES_PASSWORD")
        }.ConnectionString;
    }

    private static string Required(IConfiguration configuration, string key) =>
        configuration[key] ?? throw new InvalidOperationException(
            $"Missing configuration '{key}'. Copy .env.example to .env and fill in the values.");
}
