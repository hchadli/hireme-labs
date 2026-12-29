using System.Diagnostics;

// Do not change this file: complete Money.cs until every line says OK.
var passed = 0;
var total = 0;
var rates = new SlowRates();

Console.WriteLine("Step 1: guard");
Refuses<ArgumentOutOfRangeException>("-5 EUR is refused", () => new Money(-5m, "EUR"));
Refuses<ArgumentException>("10 JPY is refused", () => new Money(10m, "JPY"));

Console.WriteLine("Step 2: addition");
Check("100 EUR + 20 EUR = 120 EUR", () => new Money(100m, "EUR") + new Money(20m, "EUR") == new Money(120m, "EUR"));
Refuses<InvalidOperationException>("100 EUR + 20 USD is refused", () => new Money(100m, "EUR") + new Money(20m, "USD"));

Console.WriteLine("Step 3: split");
Check("100 EUR / 3 = 33.34 + 33.33 + 33.33", () =>
    new Money(100m, "EUR").Split(3).Select(m => m.Amount).SequenceEqual([33.34m, 33.33m, 33.33m]));
Refuses<InvalidOperationException>("0.02 EUR / 3 is refused", () => new Money(0.02m, "EUR").Split(3));

Console.WriteLine("Step 4: switch and LINQ");
Check("fee on 50 EUR = 5 EUR", () => new Money(50m, "EUR").Fee() == new Money(5m, "EUR"));
Check("fee on 120 EUR = 6 EUR", () => new Money(120m, "EUR").Fee() == new Money(6m, "EUR"));
Check("fee on 2000 EUR = 40 EUR", () => new Money(2000m, "EUR").Fee() == new Money(40m, "EUR"));
Check("totals per currency", () =>
    Money.TotalsByCurrency(
    [
        new(100m, "EUR"),
        new(40m, "USD"),
        new(20.50m, "EUR"),
        new(9.50m, "USD"),
        new(70m, "GBP"),
    ])
    .OrderBy(m => m.Currency)
    .SequenceEqual([new(120.50m, "EUR"), new(70m, "GBP"), new(49.50m, "USD")]));

Console.WriteLine("Step 5: await");
await CheckAsync("50 conversions in under 1 second", async () =>
{
    var invoices = Enumerable.Repeat(new Money(100m, "EUR"), 50);
    var clock = Stopwatch.StartNew();
    var converted = await Money.ConvertAllAsync(invoices, "USD", rates, CancellationToken.None);
    return clock.ElapsedMilliseconds < 1000
        && converted.Count == 50
        && converted[0] == new Money(108m, "USD");
});
await CheckAsync("a token cancelled after 100 ms stops the conversion", async () =>
{
    using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
    try
    {
        await new Money(100m, "EUR").ConvertAsync("USD", rates, cancel.Token);
        return false;
    }
    catch (OperationCanceledException)
    {
        return true;
    }
});

Console.WriteLine();
Console.WriteLine($"{passed}/{total} OK");

void Check(string label, Func<bool> test)
{
    bool ok;
    try
    {
        ok = test();
    }
    catch (Exception)
    {
        ok = false;
    }

    Report(label, ok);
}

async Task CheckAsync(string label, Func<Task<bool>> test)
{
    bool ok;
    try
    {
        ok = await test();
    }
    catch (Exception)
    {
        ok = false;
    }

    Report(label, ok);
}

void Refuses<TException>(string label, Func<object> action) where TException : Exception
{
    bool ok;
    try
    {
        action();
        ok = false;
    }
    catch (Exception ex)
    {
        ok = ex is TException;
    }

    Report(label, ok);
}

void Report(string label, bool ok)
{
    total++;
    passed += ok ? 1 : 0;
    Console.WriteLine($"  {(ok ? "OK" : "KO")}  {label}");
}
