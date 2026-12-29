using HireMe.Domain;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
var app = builder.Build();

var missions = new List<Mission>
{
    new(1, "Build a website for a bakery", 1500m),
    new(2, "Repair a slow SQL query", 400m)
};

app.MapHealthChecks("/health");
app.MapGet("/missions", () => missions);

app.Run();
