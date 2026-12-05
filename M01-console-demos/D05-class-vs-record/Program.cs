// Demo D05: the same data as a class and as a record.
var firstClass = new MoneyClass(120m, "EUR");
var secondClass = new MoneyClass(120m, "EUR");
Console.WriteLine($"class  == : {firstClass == secondClass}");
Console.WriteLine($"class  text: {firstClass}");

var firstRecord = new Money(120m, "EUR");
var secondRecord = new Money(120m, "EUR");
Console.WriteLine($"record == : {firstRecord == secondRecord}");
Console.WriteLine($"record text: {firstRecord}");

var inDollars = firstRecord with { Currency = "USD" };
Console.WriteLine($"record with: {inDollars}");
Console.WriteLine($"original unchanged: {firstRecord}");

Console.WriteLine($"a record is a class: {typeof(Money).IsClass}");

public class MoneyClass
{
    public decimal Amount { get; }
    public string Currency { get; }

    public MoneyClass(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }
}

public record Money(decimal Amount, string Currency)
{
    public decimal Amount { get; } = Amount > 0
        ? Amount
        : throw new ArgumentOutOfRangeException(nameof(Amount), "Amount must be positive");
}
