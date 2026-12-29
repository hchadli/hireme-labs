namespace HireMe.Domain;

// A mission and its rule: the budget must be positive.
public class Mission
{
    public int Id { get; }
    public string Title { get; }
    public decimal Budget { get; }

    public Mission(int id, string title, decimal budget)
    {
        if (budget <= 0) throw new ArgumentException("A budget must be positive.");

        Id = id;
        Title = title;
        Budget = budget;
    }
}
