// Demo D27: a list endpoint that returns one page, and the trace id and metric
// that .NET gives every request. The program starts the API and sends the requests itself.
// It needs LocalDB (installed with Visual Studio). It uses its own database, HireMe_D27.
using System.Data.Common;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

var lastSql = new LastSql();
var durations = new List<string>();

// Shown on a slide: listen to the metric ASP.NET Core publishes on its own.
using var meters = new MeterListener();
meters.InstrumentPublished = (instrument, listener) =>
{
    if (instrument.Meter.Name == "Microsoft.AspNetCore.Hosting" && instrument.Name == "http.server.request.duration")
        listener.EnableMeasurementEvents(instrument);
};
meters.SetMeasurementEventCallback<double>((instrument, value, tags, state) =>
{
    string route = "", status = "";
    foreach (var tag in tags)
    {
        if (tag.Key == "http.route") route = tag.Value?.ToString() ?? "";
        if (tag.Key == "http.response.status_code") status = tag.Value?.ToString() ?? "";
    }
    lock (durations)
        durations.Add($"{instrument.Name} = {(value * 1000).ToString("0.0", CultureInfo.InvariantCulture)} ms | route {route} | status {status}");
});
meters.Start();

var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
builder.WebHost.UseUrls("http://127.0.0.1:0");
// Logging stays on, but quiet. With no logger and no OpenTelemetry at all, .NET creates no trace.
builder.Logging.SetMinimumLevel(LogLevel.Critical);
builder.Services.AddDbContext<HireMeDbContext>(options => options
    .UseSqlServer(@"Server=(localdb)\MSSQLLocalDB;Database=HireMe_D27;Trusted_Connection=True;TrustServerCertificate=True")
    .AddInterceptors(lastSql));
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HireMeDbContext>();
    await db.Database.EnsureDeletedAsync();
    await db.Database.EnsureCreatedAsync();
    string[] topics = ["Build a booking website", "Migrate a database to Azure SQL",
        "Design a mobile app prototype", "Audit an invoicing API", "Translate a product catalogue"];
    for (var i = 1; i <= 250; i++)
        db.Missions.Add(new Mission { TitleEn = $"{topics[(i - 1) % 5]} #{i:000}", Budget = 500m + i * 25m });
    await db.SaveChangesAsync();
}

// ── On the slide: layer: API endpoint ──
app.MapGet("/v1/missions", async (int page, int pageSize,
        HireMeDbContext db, CancellationToken ct) =>
    await db.Missions
        .OrderBy(m => m.Id)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select(m => new MissionListItem(m.Id, m.TitleEn, m.Budget))
        .ToListAsync(ct));

// Demo only: the same list without paging, to compare the sizes.
app.MapGet("/v1/missions/all", async (HireMeDbContext db, CancellationToken ct) =>
    await db.Missions
        .OrderBy(m => m.Id)
        .Select(m => new MissionListItem(m.Id, m.TitleEn, m.Budget))
        .ToListAsync(ct));

// Demo only: answers the trace id .NET attached to this request.
app.MapGet("/v1/trace", () => Results.Ok(new { traceId = Activity.Current?.TraceId.ToString() }));

await app.StartAsync();
using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

Console.WriteLine("1. GET /v1/missions?page=3&pageSize=20");
var paged = await http.GetByteArrayAsync("/v1/missions?page=3&pageSize=20");
Console.WriteLine($"   {paged.Length} bytes");
foreach (var line in lastSql.Text.Split('\n').Where(l => l.StartsWith("ORDER BY") || l.StartsWith("OFFSET")))
    Console.WriteLine("   " + line.TrimEnd());

Console.WriteLine("2. GET /v1/missions/all (no paging)");
var all = await http.GetByteArrayAsync("/v1/missions/all");
Console.WriteLine($"   {all.Length} bytes");

Console.WriteLine("3. a request that arrives with a tracking number (the traceparent header)");
const string traceId = "4bf92f3577b34da6a3ce929d0e0e4736";
using (var request = new HttpRequestMessage(HttpMethod.Get, "/v1/trace"))
{
    request.Headers.Add("traceparent", $"00-{traceId}-00f067aa0ba902b7-01");
    var response = await http.SendAsync(request);
    Console.WriteLine($"   sent     : {traceId}");
    Console.WriteLine($"   API says : {await response.Content.ReadAsStringAsync()}");
}

await app.StopAsync();

Console.WriteLine("4. the metric .NET recorded for each request, without any code of ours");
foreach (var line in durations)
    Console.WriteLine("   " + line);

public record MissionListItem(int Id, string TitleEn, decimal Budget);

public class Mission
{
    public int Id { get; set; }
    public string TitleEn { get; set; } = "";
    public decimal Budget { get; set; }
}

public class HireMeDbContext(DbContextOptions<HireMeDbContext> options) : DbContext(options)
{
    public DbSet<Mission> Missions => Set<Mission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Mission>(mission =>
        {
            mission.Property(m => m.TitleEn).HasMaxLength(200);
            mission.Property(m => m.Budget).HasColumnType("decimal(18,2)");
        });
}

/// <summary>Remembers the text of the last SQL query EF Core sent.</summary>
public class LastSql : DbCommandInterceptor
{
    public string Text { get; private set; } = "";

    public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
        DbDataReader result, CancellationToken cancellationToken = default)
    {
        Text = command.CommandText.Replace("\r", "");
        return new(result);
    }
}
