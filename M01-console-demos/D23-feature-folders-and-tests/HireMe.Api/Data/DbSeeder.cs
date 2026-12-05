namespace HireMe.Api.Data;

public static class DbSeeder
{
    /// <summary>Drops and recreates the database, then inserts the demo rows.</summary>
    public static async Task ResetAsync(HireMeDbContext db)
    {
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
        Seed(db);
    }

    /// <summary>
    /// Mission 1: proposal 1 (Accepted) and proposal 2 (Submitted).
    /// Mission 2: proposal 3 (Submitted).
    /// </summary>
    public static void Seed(HireMeDbContext db)
    {
        var website = new Mission { Title = "Redesign the company website", Budget = 4000m };
        var mobile = new Mission { Title = "Build a mobile app prototype", Budget = 6500m };
        var amina = new Freelancer { DisplayName = "Amina Lambert", Email = "amina@freelancers.example" };
        var jonas = new Freelancer { DisplayName = "Jonas Peeters", Email = "jonas@freelancers.example" };

        // One SaveChanges per row keeps the generated ids predictable: 1, 2, 3.
        Save(db, website);
        Save(db, mobile);
        Save(db, amina);
        Save(db, jonas);
        Save(db, NewProposal(website, amina, 55m, "I redesigned three similar sites.", ProposalStatus.Accepted));
        Save(db, NewProposal(website, jonas, 48m, "I can start on Monday.", ProposalStatus.Submitted));
        Save(db, NewProposal(mobile, jonas, 60m, "Five years of mobile experience.", ProposalStatus.Submitted));
    }

    private static Proposal NewProposal(Mission mission, Freelancer freelancer,
        decimal rate, string coverLetter, ProposalStatus status) => new()
        {
            MissionId = mission.Id,
            Freelancer = freelancer,
            ProposedRate = rate,
            CoverLetter = coverLetter,
            Status = status,
        };

    private static void Save(HireMeDbContext db, object entity)
    {
        db.Add(entity);
        db.SaveChanges();
    }
}
