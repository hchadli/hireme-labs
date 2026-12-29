using HireMe.Domain;

namespace HireMe.Tests;

public class MissionTests
{
    [Fact]
    public void A_mission_keeps_its_budget()
    {
        var mission = new Mission(1, "Build a website", 1500m);

        Assert.Equal(1500m, mission.Budget);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void A_mission_refuses_a_budget_that_is_not_positive(int budget)
    {
        Assert.Throws<ArgumentException>(() => new Mission(1, "Build a website", budget));
    }
}
