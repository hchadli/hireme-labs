using System.Security.Claims;

namespace HireMe.Api;

// The names of the rules, written once. An endpoint uses Policies.AdminOnly, never the text "AdminOnly".
public static class Policies
{
    public const string CanReadMissions = nameof(CanReadMissions);
    public const string CanPublishMissions = nameof(CanPublishMissions);
    public const string AdminOnly = nameof(AdminOnly);
}

public static class ClaimsPrincipalExtensions
{
    // The scopes travel in ONE claim, separated by spaces: "Missions.Read Missions.Write".
    public static bool HasScope(this ClaimsPrincipal user, string scope) =>
        (user.FindFirst("scp")?.Value ?? "").Split(' ').Contains(scope);
}

// "Who is calling?", for the use cases. They do not know HTTP.
public interface ICurrentUser
{
    string Id { get; }
    bool IsAdmin { get; }
}

public class CurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    public string Id => http.HttpContext!.User.FindFirst("sub")!.Value;
    public bool IsAdmin => http.HttpContext!.User.IsInRole("Admin");
}

// How the documentation page signs a user in. Empty = not configured (local test tokens only).
public class SignInOptions
{
    public string AuthorizationUrl { get; set; } = "";
    public string TokenUrl { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string[] Scopes { get; set; } = [];

    public bool IsConfigured => AuthorizationUrl != "" && TokenUrl != "" && ClientId != "";
}
