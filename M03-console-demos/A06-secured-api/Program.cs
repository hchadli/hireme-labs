// A06 - The HireMe API, secured. The same code trusts local test tokens or Entra ID:
//       only the configuration changes.
// Run (local tokens): dotnet run                       then open http://localhost:5080/scalar/
// Run (Entra ID)    : dotnet run --launch-profile entra   (after filling appsettings.Entra.json)

using System.Security.Claims;
using HireMe.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
SignInOptions signIn = builder.Configuration.GetSection("SignIn").Get<SignInOptions>() ?? new();

// ---------- 1. WHO is calling? The three settings come from "Authentication:Schemes:Bearer" ----------
builder.Services.AddAuthentication().AddJwtBearer(options =>
{
    options.MapInboundClaims = false;                              // keep the claim names of the token: sub, roles, scp
    options.TokenValidationParameters.RoleClaimType = "roles";
    options.TokenValidationParameters.NameClaimType = "name";
});

// ---------- 2. MAY they? The rules, each with a name, in one place ----------
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())    // closed by default
    .AddPolicy(Policies.CanReadMissions, policy => policy.RequireAssertion(context =>
        context.User.HasScope("Missions.Read") || context.User.IsInRole("Missions.Read.All")))
    .AddPolicy(Policies.CanPublishMissions, policy => policy
        .RequireRole("Client")
        .RequireAssertion(context => context.User.HasScope("Missions.Write")))
    .AddPolicy(Policies.AdminOnly, policy => policy.RequireRole("Admin"));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddSingleton<MissionStore>();
builder.Services.AddProblemDetails();                              // errors as RFC 9457 Problem Details
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod()));   // the Angular app

// ---------- 3. The OpenAPI document says HOW to authenticate ----------
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, context, cancellationToken) =>
{
    document.Components ??= new OpenApiComponents();
    document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();

    document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT",
        Description = "Paste a token, for example one made by: dotnet user-jwts create",
    };

    if (signIn.IsConfigured)
    {
        document.Components.SecuritySchemes["OAuth2"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.OAuth2,
            Flows = new OpenApiOAuthFlows
            {
                AuthorizationCode = new OpenApiOAuthFlow
                {
                    AuthorizationUrl = new Uri(signIn.AuthorizationUrl),
                    TokenUrl = new Uri(signIn.TokenUrl),
                    Scopes = signIn.Scopes.ToDictionary(scope => scope, scope => scope.Split('/').Last()),
                },
            },
        };
    }

    string scheme = signIn.IsConfigured ? "OAuth2" : "Bearer";
    document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(scheme, document)] = [] }];
    return Task.CompletedTask;
}));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();           // 401, 403 and 404 get a Problem Details body too
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// ---------- the documentation: open, so that one can sign in FROM it ----------
app.MapOpenApi().AllowAnonymous();
app.MapScalarApiReference(options =>
{
    options.WithTitle("HireMe API");
    if (!signIn.IsConfigured) return;

    options.AddPreferredSecuritySchemes(["OAuth2"])
           .AddAuthorizationCodeFlow("OAuth2", flow => flow
               .WithClientId(signIn.ClientId)
               .WithPkce(Pkce.Sha256)                              // authorization code + PKCE: no secret in the browser
               .WithSelectedScopes(signIn.Scopes)
               .WithRedirectUri("http://localhost:5080/scalar/"));
}).AllowAnonymous();

// ---------- the endpoints ----------
app.MapGet("/health", () => "Healthy").AllowAnonymous();

// No rule written here: the fallback policy applies (signed in).
app.MapGet("/v1/me", (ClaimsPrincipal user) =>
    user.Claims.Select(claim => new { claim.Type, claim.Value }));

app.MapGet("/v1/missions", (MissionStore store) => store.All)
   .RequireAuthorization(Policies.CanReadMissions);

app.MapPost("/v1/missions", (NewMission body, MissionStore store, ICurrentUser currentUser) =>
{
    Mission mission = store.Add(body.Title, body.Budget, ownerId: currentUser.Id);     // the owner comes from the token
    return Results.Created($"/v1/missions/{mission.Id}", mission);
}).RequireAuthorization(Policies.CanPublishMissions);

app.MapPut("/v1/missions/{id:int}/budget", (int id, NewBudget body, MissionStore store, ICurrentUser currentUser) =>
{
    Mission? mission = store.Find(id);
    if (mission is null) return Results.NotFound();

    bool isOwner = mission.OwnerId == currentUser.Id;
    if (!isOwner && !currentUser.IsAdmin) return Results.Forbid();                     // 403: not your mission

    mission.Budget = body.Budget;
    return Results.NoContent();
}).RequireAuthorization(Policies.CanPublishMissions);

app.MapDelete("/v1/missions/{id:int}", (int id, MissionStore store) =>
    store.Remove(id) ? Results.NoContent() : Results.NotFound())
   .RequireAuthorization(Policies.AdminOnly);

Banner.Show(app.Configuration, signIn);
app.Run();
