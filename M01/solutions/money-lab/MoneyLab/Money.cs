public record Money(decimal Amount, string Currency)
{
    public decimal Amount { get; } = Amount > 0
        ? Amount
        : throw new ArgumentOutOfRangeException(nameof(Amount), "Amount must be positive");

    public string Currency { get; } = Currency is "EUR" or "USD" or "GBP"
        ? Currency
        : throw new ArgumentException($"Unknown currency {Currency}", nameof(Currency));

    public static Money operator +(Money a, Money b) => a.Currency == b.Currency
        ? new Money(a.Amount + b.Amount, a.Currency)
        : throw new InvalidOperationException($"Cannot add {a.Currency} and {b.Currency}");

    public IReadOnlyList<Money> Split(int parts)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(parts);

        var cents = (long)(Amount * 100);
        if (cents < parts)
        {
            throw new InvalidOperationException($"Cannot split {Amount} {Currency} into {parts} parts");
        }

        var share = cents / parts;
        var remainder = cents % parts;

        return Enumerable.Range(0, parts)
            .Select(i => new Money((share + (i < remainder ? 1 : 0)) / 100m, Currency))
            .ToList();
    }

    public Money Fee()
    {
        var rate = Amount switch
        {
            < 100m => 0.10m,
            < 1000m => 0.05m,
            _ => 0.02m
        };

        return new Money(Math.Round(Amount * rate, 2, MidpointRounding.AwayFromZero), Currency);
    }

    public static IEnumerable<Money> TotalsByCurrency(IEnumerable<Money> amounts) => amounts
        .GroupBy(m => m.Currency)
        .Select(g => g.Aggregate((a, b) => a + b));

    public async Task<Money> ConvertAsync(string to, IExchangeRates rates, CancellationToken ct)
    {
        var rate = await rates.GetRateAsync(Currency, to, ct);
        return new Money(Math.Round(Amount * rate, 2, MidpointRounding.AwayFromZero), to);
    }

    public static async Task<IReadOnlyList<Money>> ConvertAllAsync(
        IEnumerable<Money> amounts, string to, IExchangeRates rates, CancellationToken ct)
    {
        var conversions = amounts.Select(m => m.ConvertAsync(to, rates, ct));
        return await Task.WhenAll(conversions);
    }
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
