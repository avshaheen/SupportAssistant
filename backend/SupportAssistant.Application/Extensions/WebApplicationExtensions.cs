using SupportAssistant.DataAccess;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace SupportAssistant.Application.Extensions;

public static class WebApplicationExtensions
{
    /// <summary>
    /// Code-first: creates the database (if missing), the pgvector extension and all tables,
    /// by applying the EF Core migrations from SupportAssistant.DataAccess/Migrations.
    /// </summary>
    public static async Task ApplyMigrationsAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (!dbContext.Database.GetMigrations().Any())
        {
            throw new InvalidOperationException(
                "No migrations found. In Package Manager Console run: Add-Migration InitialCreate " +
                "(Default project: SupportAssistant.DataAccess, Startup project: SupportAssistant.Application)");
        }

        await dbContext.Database.MigrateAsync();

        // The "vector" type may have just been created: tell Npgsql to reload its list of types.
        if (dbContext.Database.GetDbConnection() is NpgsqlConnection connection)
        {
            await connection.OpenAsync();
            await connection.ReloadTypesAsync();
            await connection.CloseAsync();
        }
    }
}
