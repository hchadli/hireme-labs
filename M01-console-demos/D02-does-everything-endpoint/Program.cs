// Demo D02: one endpoint that validates, saves, sends the e-mail and builds the response.
// The program starts the API, calls it twice, then reads the table. Nothing to type but `dotnet run`.
// It needs LocalDB (installed with Visual Studio). It uses its own database, HireMe_D02.
using System.Net.Http.Json;
using System.Net.Mail;
using Microsoft.Data.SqlClient;

const string Master = @"Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=true";
var pickup = Path.Combine(Path.GetTempPath(), "hireme-d02-mail");

await Sql(Master, """
    IF DB_ID('HireMe_D02') IS NOT NULL
    BEGIN
        ALTER DATABASE HireMe_D02 SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
        DROP DATABASE HireMe_D02;
    END;
    CREATE DATABASE HireMe_D02;
    """);
await Sql(Demo.ConnectionString, """
    CREATE TABLE Missions (
        Id     INT IDENTITY PRIMARY KEY,
        Title  NVARCHAR(200)  NOT NULL,
        Budget DECIMAL(18,2)  NOT NULL,
        Status NVARCHAR(20)   NOT NULL
    );
    """);
Directory.CreateDirectory(pickup);

var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Logging.ClearProviders();
var app = builder.Build();

// ── On the slide: the endpoint that does everything ─────────────────────────────────────────
app.MapPost("/v1/missions", async (CreateMissionRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.Title) || request.Budget <= 0)
        return Results.BadRequest(new { error = "Title required, Budget must be > 0" });
    await using var connection = new SqlConnection(Demo.ConnectionString);
    const string sql = "INSERT INTO Missions (Title, Budget, Status) " +
                       "OUTPUT INSERTED.Id VALUES (@title, @budget, @status)";
    const string status = "Open";
    await using var command = new SqlCommand(sql, connection);
    command.Parameters.AddWithValue("@title", request.Title);
    command.Parameters.AddWithValue("@budget", request.Budget);
    command.Parameters.AddWithValue("@status", status);
    await connection.OpenAsync();
    var id = (int)(await command.ExecuteScalarAsync())!;

    // No real mail server here: the message is written as a file in a folder.
    using var smtp = new SmtpClient("smtp.hireme.test");
    smtp.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
    smtp.PickupDirectoryLocation = pickup;
    await smtp.SendMailAsync("noreply@hireme.test", request.ClientEmail,
        "Your mission is published", $"Mission #{id} \"{request.Title}\" is now open to proposals.");

    return Results.Created($"/v1/missions/{id}", new { id, request.Title, request.Budget, status });
});
// ────────────────────────────────────────────────────────────────────────────────────────

await app.StartAsync();
using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

Console.WriteLine("1. the mail folder exists: POST /v1/missions");
await Post(new CreateMissionRequest("Build landing page", 2500m, "client@acme.example"));

Console.WriteLine("2. the mail folder is gone (the mail server is down): POST /v1/missions");
Directory.Delete(pickup, recursive: true);
await Post(new CreateMissionRequest("Migrate legacy CRM", 4000m, "client@acme.example"));

Console.WriteLine("3. what the table holds now: SELECT Id, Title, Budget, Status FROM Missions");
await using (var connection = new SqlConnection(Demo.ConnectionString))
{
    await connection.OpenAsync();
    await using var select = new SqlCommand("SELECT Id, Title, Budget, Status FROM Missions", connection);
    await using var reader = await select.ExecuteReaderAsync();
    while (await reader.ReadAsync())
        Console.WriteLine(FormattableString.Invariant(
            $"   {reader.GetInt32(0)} {reader.GetString(1)} {reader.GetDecimal(2):0.00} {reader.GetString(3)}"));
}
Console.WriteLine("   The second client received a 500, and mission 2 exists anyway.");

await app.StopAsync();

async Task Post(CreateMissionRequest request)
{
    var response = await http.PostAsJsonAsync("/v1/missions", request);
    Console.WriteLine($"   HTTP/1.1 {(int)response.StatusCode} {response.ReasonPhrase}");
    var body = await response.Content.ReadAsStringAsync();
    Console.WriteLine("   " + body.Split('\n')[0].Trim());
}

static async Task Sql(string connectionString, string sql)
{
    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync();
    await using var command = new SqlCommand(sql, connection);
    await command.ExecuteNonQueryAsync();
}

public record CreateMissionRequest(string Title, decimal Budget, string ClientEmail);

public static class Demo
{
    // The slide says Database=HireMe. The demo uses its own database, so it never touches yours.
    public const string ConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=HireMe_D02;Integrated Security=true";
}
