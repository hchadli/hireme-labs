// Demo D11: three lifetimes. Each object gets a number when it is built,
// so you can count how many of each the container makes.
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddSingleton<Menu>();     // one per application
services.AddScoped<Table>();       // one per request
services.AddTransient<Napkin>();   // one per injection

using var container = services.BuildServiceProvider();

// One scope stands for one HTTP request. Each request asks twice for every service.
for (var request = 1; request <= 2; request++)
{
    using var scope = container.CreateScope();
    var provider = scope.ServiceProvider;
    Console.WriteLine($"request {request}");
    Console.WriteLine($"   singleton: {provider.GetRequiredService<Menu>()}, {provider.GetRequiredService<Menu>()}");
    Console.WriteLine($"   scoped   : {provider.GetRequiredService<Table>()}, {provider.GetRequiredService<Table>()}");
    Console.WriteLine($"   transient: {provider.GetRequiredService<Napkin>()}, {provider.GetRequiredService<Napkin>()}");
}

Console.WriteLine($"built in total: {Menu.Built} menu, {Table.Built} tables, {Napkin.Built} napkins");

public class Menu
{
    public static int Built;
    private readonly int number = ++Built;
    public override string ToString() => $"menu #{number}";
}

public class Table
{
    public static int Built;
    private readonly int number = ++Built;
    public override string ToString() => $"table #{number}";
}

public class Napkin
{
    public static int Built;
    private readonly int number = ++Built;
    public override string ToString() => $"napkin #{number}";
}
