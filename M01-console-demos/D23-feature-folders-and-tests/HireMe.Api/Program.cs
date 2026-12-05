using System.Text.Json.Serialization;
using FluentValidation;
using HireMe.Api.Common;
using HireMe.Api.Data;
using HireMe.Api.Features.Missions;
using HireMe.Api.Features.Proposals;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddDbContext<HireMeDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("HireMe")));
builder.Services.AddValidatorsFromAssemblyContaining<CreateMissionValidator>();
builder.Services.AddScoped<IEmailSender, LoggingEmailSender>();
builder.Services.AddScoped<AcceptProposalHandler>();
builder.Services.ConfigureHttpJsonOptions(json =>
    json.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();

// Demo helper: start with --Database:Reset=true to drop, recreate and seed the database.
if (app.Configuration.GetValue<bool>("Database:Reset"))
{
    using var scope = app.Services.CreateScope();
    await DbSeeder.ResetAsync(scope.ServiceProvider.GetRequiredService<HireMeDbContext>());
}

app.MapCreateMission();
app.MapAcceptProposal();

app.Run();
