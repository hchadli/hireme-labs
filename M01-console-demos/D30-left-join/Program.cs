// Demo D30: "all missions, with the freelancer who was accepted, if there is one".
// Join keeps only the missions that have an accepted proposal. LeftJoin keeps them all.
// EF Core turns each one into the SQL you already know: INNER JOIN and LEFT JOIN.
// It needs LocalDB (installed with Visual Studio). It uses its own database, HireMe_D30.
using Microsoft.EntityFrameworkCore;

var ct = CancellationToken.None;
await Seed();

Console.WriteLine("1. Join: only the missions that have an accepted proposal");
await using (var db = Db.Create())
{
    var query = db.Missions
        .Join(db.Proposals.Where(p => p.Accepted),
            m => m.Id,
            p => p.MissionId,
            (m, p) => new MissionRow(m.TitleEn, p.Freelancer));
    await Show(query);
}

Console.WriteLine("2. LeftJoin: every mission, with its freelancer when there is one");
await using (var db = Db.Create())
{
    // ── On the slide ──
    var query = db.Missions
        .LeftJoin(db.Proposals.Where(p => p.Accepted),
            m => m.Id,
            p => p.MissionId,
            (m, p) => new MissionRow(m.TitleEn, p == null ? null : p.Freelancer));
    await Show(query);
}

async Task Show(IQueryable<MissionRow> query)
{
    var rows = (await query.ToListAsync(ct)).OrderBy(row => row.Mission).ToList();   // sorted for the display only
    Console.WriteLine($"   rows: {rows.Count}");
    foreach (var row in rows)
        Console.WriteLine($"   {row.Mission,-20} {row.Freelancer ?? "(nobody yet)"}");
    Console.WriteLine("   " + string.Join(" ", query.ToQueryString().Split('\n').Select(l => l.Trim())));
}

async Task Seed()
{
    await using var db = Db.Create();
    await db.Database.EnsureDeletedAsync(ct);
    await db.Database.EnsureCreatedAsync(ct);

    var logo = new Mission { TitleEn = "Logo redesign" };
    var booking = new Mission { TitleEn = "Booking website" };
    var newsletter = new Mission { TitleEn = "Newsletter template" };
    var audit = new Mission { TitleEn = "Security audit" };
    db.Missions.AddRange(logo, booking, newsletter, audit);
    await db.SaveChangesAsync(ct);

    db.Proposals.AddRange(
        new Proposal { MissionId = logo.Id, Freelancer = "Amira", Accepted = true },
        new Proposal { MissionId = logo.Id, Freelancer = "Jonas", Accepted = false },
        new Proposal { MissionId = booking.Id, Freelancer = "Lea", Accepted = true },
        new Proposal { MissionId = newsletter.Id, Freelancer = "Jonas", Accepted = false });
    await db.SaveChangesAsync(ct);
    Console.WriteLine("0. database HireMe_D30 created: 4 missions, 2 of them with an accepted proposal");
}

public record MissionRow(string Mission, string? Freelancer);

public class Mission
{
    public int Id { get; set; }
    public string TitleEn { get; set; } = "";
}

public class Proposal
{
    public int Id { get; set; }
    public int MissionId { get; set; }
    public string Freelancer { get; set; } = "";
    public bool Accepted { get; set; }
}

public class HireMeDbContext(DbContextOptions<HireMeDbContext> options) : DbContext(options)
{
    public DbSet<Mission> Missions => Set<Mission>();
    public DbSet<Proposal> Proposals => Set<Proposal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Mission>().Property(m => m.TitleEn).HasMaxLength(200);
        modelBuilder.Entity<Proposal>(builder =>
        {
            builder.Property(p => p.Freelancer).HasMaxLength(100);
            builder.HasOne<Mission>().WithMany().HasForeignKey(p => p.MissionId);
        });
    }
}

public static class Db
{
    public const string ConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=HireMe_D30;Trusted_Connection=True;TrustServerCertificate=True";

    public static HireMeDbContext Create() => new(new DbContextOptionsBuilder<HireMeDbContext>()
        .UseSqlServer(ConnectionString)
        .Options);
}
