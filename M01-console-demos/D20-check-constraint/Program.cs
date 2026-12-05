// Demo D20: EF Core writes the schema, the database accepts a rating of 7,
// then two lines of configuration make the schema refuse it.
// It needs LocalDB (installed with Visual Studio). It uses its own database, HireMe_D20.
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

const string InsertSeven = """
    INSERT INTO Reviews (ContractId, AuthorId, Rating, Comment, CreatedAt)
    VALUES (1, 1, 7, N'Best freelancer ever', SYSUTCDATETIME());
    """;

// ── On the slide: EF Core writes the CREATE TABLE ──
Console.WriteLine("1. EF Core creates the tables. The SQL it wrote for Missions:");
await using (var db = new HireMeDbContext(withRatingCheck: false))
{
    await db.Database.EnsureDeletedAsync();
    await db.Database.EnsureCreatedAsync();
    var script = db.Database.GenerateCreateScript();
    var start = script.IndexOf("CREATE TABLE [Missions]", StringComparison.Ordinal);
    var end = script.IndexOf(");", start, StringComparison.Ordinal) + 2;
    foreach (var line in script[start..end].Split('\n'))
        Console.WriteLine("   " + line.TrimEnd());
}

// ── On the slide: no C# runs here, only SQL, the way the grader does it ──
Console.WriteLine("2. Direct SQL, no API, no validator: INSERT a review with Rating = 7");
await Sql(InsertSeven);
await PrintReviews();

// ── On the slide: the two lines of configuration, turned into SQL by EF Core ──
Console.WriteLine("3. Two lines of configuration are added. EF Core turns them into this SQL:");
var alterTable = AddedByTheRatingCheck();
Console.WriteLine("   " + alterTable);

Console.WriteLine("4. Run it while the row with Rating = 7 is still there:");
await Sql(alterTable);

Console.WriteLine("5. DELETE FROM Reviews WHERE Rating = 7, then run it again:");
await Sql("DELETE FROM Reviews WHERE Rating = 7;");
await Sql(alterTable);
Console.WriteLine("   constraint CK_Reviews_Rating_Range added");

Console.WriteLine("6. The same INSERT with Rating = 7:");
await Sql(InsertSeven);
await PrintReviews();

// What `dotnet ef migrations add AddReviewRatingCheck` computes: the difference between two models.
static string AddedByTheRatingCheck()
{
    using var before = new HireMeDbContext(withRatingCheck: false);
    using var after = new HireMeDbContext(withRatingCheck: true);
    var afterModel = after.GetService<IDesignTimeModel>().Model;
    var operations = after.GetService<IMigrationsModelDiffer>().GetDifferences(
        before.GetService<IDesignTimeModel>().Model.GetRelationalModel(),
        afterModel.GetRelationalModel());
    var commands = after.GetService<IMigrationsSqlGenerator>().Generate(operations, afterModel);
    return string.Join(" ", commands.Select(c => c.CommandText.Trim()));
}

static async Task Sql(string sql)
{
    await using var connection = new SqlConnection(HireMeDbContext.ConnectionString);
    await connection.OpenAsync();
    await using var command = new SqlCommand(sql, connection);
    try
    {
        await command.ExecuteNonQueryAsync();
    }
    catch (SqlException ex)
    {
        Console.WriteLine($"   Msg {ex.Number}, Level {ex.Class}, State {ex.State}");
        foreach (var line in ex.Message.Split('\n'))
            Console.WriteLine("   " + line.TrimEnd());
    }
}

static async Task PrintReviews()
{
    await using var connection = new SqlConnection(HireMeDbContext.ConnectionString);
    await connection.OpenAsync();
    await using var command = new SqlCommand("SELECT Id, ContractId, Rating FROM Reviews", connection);
    await using var reader = await command.ExecuteReaderAsync();
    Console.WriteLine("   Id          ContractId  Rating");
    Console.WriteLine("   ----------- ----------- -----------");
    var rows = 0;
    while (await reader.ReadAsync())
    {
        rows++;
        Console.WriteLine($"   {reader.GetInt32(0),11} {reader.GetInt32(1),11} {reader.GetInt32(2),11}");
    }
    Console.WriteLine($"   ({rows} rows)");
}

public enum MissionStatus { Draft, Open, InProgress, Completed, Cancelled }

public class Mission
{
    public int Id { get; set; }
    public string TitleEn { get; set; } = "";
    public decimal Budget { get; set; }
    public MissionStatus Status { get; set; }
}

public class Review
{
    public int Id { get; set; }
    public int ContractId { get; set; }
    public int AuthorId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class HireMeDbContext(bool withRatingCheck) : DbContext
{
    public const string ConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=HireMe_D20;Trusted_Connection=True;TrustServerCertificate=True";

    public bool WithRatingCheck => withRatingCheck;
    public DbSet<Mission> Missions => Set<Mission>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnConfiguring(DbContextOptionsBuilder options) => options
        .UseSqlServer(ConnectionString)
        .ReplaceService<IModelCacheKeyFactory, RatingCheckModelCacheKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ── On the slide ──
        modelBuilder.Entity<Mission>(builder =>
        {
            builder.Property(m => m.TitleEn).HasMaxLength(200);
            builder.Property(m => m.Budget).HasColumnType("decimal(18,2)");
            builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<Review>(builder =>
        {
            builder.Property(r => r.Comment).HasMaxLength(2000);

            // ── On the slide ──
            if (withRatingCheck)
                builder.ToTable(t => t.HasCheckConstraint(                     // ← added
                    "CK_Reviews_Rating_Range", "[Rating] BETWEEN 1 AND 5"));   // ← added
        });
    }
}

// Demo plumbing: lets the same DbContext class describe the schema before and after the two lines.
public class RatingCheckModelCacheKey : IModelCacheKeyFactory
{
    public object Create(DbContext context, bool designTime) =>
        (context.GetType(), ((HireMeDbContext)context).WithRatingCheck, designTime);
}
