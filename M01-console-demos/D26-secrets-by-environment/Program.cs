// Demo D26: the same key in every environment, ConnectionStrings:HireMe.
// Only the place the value comes from changes, and it is never a file of the repository.
// The program prints one line and stops: it never opens a port and never connects to a database.
using System.Data.Common;

var builder = WebApplication.CreateBuilder(args);
var env = builder.Environment.EnvironmentName;

var connectionString = builder.Configuration.GetConnectionString("HireMe");

if (connectionString is null)
{
    Console.WriteLine($"[{env}] ConnectionStrings:HireMe is not configured");
    return;
}

// Which configuration layer supplied the value? The last one that has the key wins.
var source = ((IConfigurationRoot)builder.Configuration).Providers
    .Reverse()
    .First(p => p.TryGet("ConnectionStrings:HireMe", out _));

// Never print the password or the whole connection string.
var parts = new DbConnectionStringBuilder { ConnectionString = connectionString };
var hasPassword = parts.ContainsKey("Password") ? "yes" : "no";
Console.WriteLine($"[{env}] source: {source} | server: {parts["Server"]} | password: {hasPassword}");
