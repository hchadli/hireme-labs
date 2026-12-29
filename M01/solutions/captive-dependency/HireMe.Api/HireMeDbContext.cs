// layer: Infrastructure (EF Core)
using Microsoft.EntityFrameworkCore;

namespace HireMe.Api;

public enum MissionStatus { Draft, Open, InProgress, Completed, Cancelled }

public class Client
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
}

public class Mission
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public string TitleEn { get; set; } = "";
    public MissionStatus Status { get; set; }
}

public class HireMeDbContext(DbContextOptions<HireMeDbContext> options) : DbContext(options)
{
    public DbSet<Mission> Missions => Set<Mission>();
    public DbSet<Client> Clients => Set<Client>();

    // One client with two draft missions, so the demo starts from a known state.
    public void Seed()
    {
        Clients.Add(new Client { Id = 1, Name = "Acme", Email = "old@acme.example" });
        Missions.Add(new Mission { Id = 1, ClientId = 1, TitleEn = "Build landing page" });
        Missions.Add(new Mission { Id = 2, ClientId = 1, TitleEn = "Translate product brochure" });
        SaveChanges();
    }
}
