using HireMe.Api.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace HireMe.Tests;

/// <summary>
/// Hosts the real API in-process (real Program.cs, real middleware, real SQL Server database)
/// and resets the database to the demo rows once per test class.
/// The connection string is in appsettings.json: LocalDB, database HireMe_D23.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        await DbSeeder.ResetAsync(scope.ServiceProvider.GetRequiredService<HireMeDbContext>());
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;
}
