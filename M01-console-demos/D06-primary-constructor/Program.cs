// Demo D06: the same class with a classic and a primary constructor.
Console.WriteLine($"classic: {new ClassicPublisher("smtp").Sender()}");

var primary = new PrimaryPublisher("smtp");
Console.WriteLine($"primary: {primary.Sender()}");
Console.WriteLine($"primary after reassigning its parameter: {primary.Reassign()}");

Console.WriteLine($"class parameter is a property: {typeof(PrimaryPublisher).GetProperty("sender") is not null}");
Console.WriteLine($"record parameter is a property: {typeof(Money).GetProperty("Currency") is not null}");

public class ClassicPublisher
{
    private readonly string _sender;

    public ClassicPublisher(string sender)
    {
        _sender = sender;
    }

    public string Sender() => _sender;
}

public class PrimaryPublisher(string sender)
{
    public string Sender() => sender;

    public string Reassign()
    {
        sender = "changed";
        return sender;
    }
}

public record Money(decimal Amount, string Currency);
