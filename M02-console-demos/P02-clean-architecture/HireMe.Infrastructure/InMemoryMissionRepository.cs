using HireMe.Application;
using HireMe.Domain;

namespace HireMe.Infrastructure;

// HOW the missions are stored. Today a list in memory; later EF Core. Nothing else changes.
public class InMemoryMissionRepository : IMissionRepository
{
    private readonly List<Mission> missions =
    [
        new Mission(1, "Logo redesign", 1200m),
        new Mission(2, "Booking website", 4500m),
    ];

    public IReadOnlyList<Mission> GetAll() => missions;
}
