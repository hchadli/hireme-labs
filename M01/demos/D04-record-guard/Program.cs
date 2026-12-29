// Demo D04: a record compares by value, and its guard refuses a bad amount.
Console.WriteLine($"same values, equal: {new Money(120m, "EUR") == new Money(120m, "EUR")}");

TryCreate(-5m);
TryCreate(0m);

static void TryCreate(decimal amount)
{
    try
    {
        _ = new Money(amount, "EUR");
        Console.WriteLine($"{amount}: created");
    }
    catch (ArgumentOutOfRangeException ex)
    {
        Console.WriteLine($"{amount}: {ex.GetType().Name}: {ex.Message}");
    }
}

public record Money(decimal Amount, string Currency)
{
    public decimal Amount { get; } = Amount > 0
        ? Amount
        : throw new ArgumentOutOfRangeException(nameof(Amount), "Amount must be positive");
}
