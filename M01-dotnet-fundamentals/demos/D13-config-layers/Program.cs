// Demo D13: the same code reads the same key, ConnectionStrings:HireMe.
// Which value it gets depends on where you run it. The program prints one line and stops:
// it never opens a port and never connects to a database.
using System.Data.Common;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var connectionString = app.Configuration.GetConnectionString("HireMe");
var server = new DbConnectionStringBuilder { ConnectionString = connectionString }["Server"];
Console.WriteLine($"Environment: {app.Environment.EnvironmentName} | database server: {server}");

// `dotnet run -- --layers` also lists the layers, lowest first. The last one that has the key wins.
if (args.Contains("--layers"))
    PrintLayers((IConfigurationRoot)app.Configuration, "  ");

static void PrintLayers(IConfigurationRoot root, string indent)
{
    foreach (var provider in root.Providers)
    {
        var hasKey = provider.TryGet("ConnectionStrings:HireMe", out _);
        Console.WriteLine($"{indent}{provider}{(hasKey ? "   <-- has ConnectionStrings:HireMe" : "")}");
        if (provider is ChainedConfigurationProvider { Configuration: IConfigurationRoot inner })
            PrintLayers(inner, indent + "    ");
    }
}
