public record Money(decimal Amount, string Currency)
{
    public decimal Amount { get; } = Amount > 0
        ? Amount
        : throw new ArgumentOutOfRangeException(nameof(Amount), "Amount must be positive");

    // Step 1: also refuse any currency other than EUR, USD and GBP.

    // Step 2: add two amounts. Two different currencies throw InvalidOperationException.
    public static Money operator +(Money a, Money b) => throw new NotImplementedException();

    // Step 3: split into parts that add up exactly, without losing a cent.
    // 100 EUR in 3 gives 33.34, 33.33, 33.33. Too few cents throws InvalidOperationException.
    public IReadOnlyList<Money> Split(int parts) => throw new NotImplementedException();

    // Step 4: with a switch expression, 10 % under 100, 5 % under 1000, otherwise 2 %.
    public Money Fee() => throw new NotImplementedException();

    // Step 4: with LINQ, one Money per currency.
    public static IEnumerable<Money> TotalsByCurrency(IEnumerable<Money> amounts) =>
        throw new NotImplementedException();

    // Step 5: ask for the rate, then return the converted amount, rounded to the cent.
    public Task<Money> ConvertAsync(string to, IExchangeRates rates, CancellationToken ct) =>
        throw new NotImplementedException();

    // Step 5: 50 conversions must finish in under 1 second, and each rate takes 500 ms.
    public static Task<IReadOnlyList<Money>> ConvertAllAsync(
        IEnumerable<Money> amounts, string to, IExchangeRates rates, CancellationToken ct) =>
        throw new NotImplementedException();
}

public interface IExchangeRates
{
    Task<decimal> GetRateAsync(string from, string to, CancellationToken ct);
}

public class SlowRates : IExchangeRates
{
    public async Task<decimal> GetRateAsync(string from, string to, CancellationToken ct)
    {
        await Task.Delay(500, ct);
        return 1.08m;
    }
}
