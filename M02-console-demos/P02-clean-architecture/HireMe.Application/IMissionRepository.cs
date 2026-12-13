using HireMe.Domain;

namespace HireMe.Application;

// What the use cases NEED from storage. Declared here, implemented in Infrastructure.
public interface IMissionRepository
{
    IReadOnlyList<Mission> GetAll();
}
