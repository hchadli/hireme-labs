using Spectre.Console;

namespace HireMe.Api;

// What the API prints when it starts: who it trusts, and who may call what.
public static class Banner
{
    public static void Show(IConfiguration configuration, SignInOptions signIn)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;

        IConfigurationSection bearer = configuration.GetSection("Authentication:Schemes:Bearer");
        string issuer = bearer["Authority"] ?? bearer["ValidIssuer"] ?? "(none)";
        string audiences = string.Join(", ", bearer.GetSection("ValidAudiences").Get<string[]>() ?? []);
        if (configuration["HideIds"] == "true") { issuer = Hide(issuer); audiences = Hide(audiences); }

        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Rule("[bold]HireMe API: who do I trust?[/]").LeftJustified());
        AnsiConsole.MarkupLine($"   tokens made by  : [green]{Markup.Escape(issuer)}[/]");
        AnsiConsole.MarkupLine($"   tokens made for : [green]{Markup.Escape(audiences)}[/]");
        AnsiConsole.MarkupLine(signIn.IsConfigured
            ? "   sign-in page    : [green]the Authorize button of Scalar signs you in (authorization code + PKCE)[/]"
            : "   sign-in page    : [yellow]none: paste a token made by 'dotnet user-jwts create'[/]");

        var table = new Table().Border(TableBorder.Rounded).AddColumn("Endpoint").AddColumn("Rule").AddColumn("Meaning")
            .AddRow("GET /health", "[green]open[/]", "everybody")
            .AddRow("GET /v1/me", "[grey](none written)[/]", "signed in: the default")
            .AddRow("GET /v1/missions", "CanReadMissions", "scope Missions.Read, or application permission Missions.Read.All")
            .AddRow("POST /v1/missions", "CanPublishMissions", "role Client AND scope Missions.Write")
            .AddRow("PUT /v1/missions/{id}/budget", "CanPublishMissions", "the same, AND the mission is yours (or you are Admin)")
            .AddRow("DELETE /v1/missions/{id}", "AdminOnly", "role Admin");
        AnsiConsole.Write(new Padder(table, new Padding(3, 0, 0, 0)));
        AnsiConsole.MarkupLine("   Documentation: [blue]http://localhost:5080/scalar/[/]      Stop: Ctrl+C");
    }

    private static string Hide(string text) =>
        System.Text.RegularExpressions.Regex.Replace(text, "[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}", "<id>");
}
