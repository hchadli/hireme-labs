// layer: API startup (Program.cs)
// Nothing in this file says "Development" or "Production".
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => $"Hello from HireMe, running in {app.Environment.EnvironmentName}");

app.Run();
