namespace HireMe.Api.Data;

public enum MissionStatus { Draft, Open, InProgress, Completed, Cancelled }

public enum ProposalStatus { Submitted, Accepted }

public class Mission
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public decimal Budget { get; set; }
    public MissionStatus Status { get; set; } = MissionStatus.Open;
}

public class Freelancer
{
    public int Id { get; set; }
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";
}

public class Proposal
{
    public int Id { get; set; }
    public int MissionId { get; set; }
    public int FreelancerId { get; set; }
    public decimal ProposedRate { get; set; }
    public string CoverLetter { get; set; } = "";
    public ProposalStatus Status { get; set; } = ProposalStatus.Submitted;

    public Freelancer Freelancer { get; set; } = null!;
}
