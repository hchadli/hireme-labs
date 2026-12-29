namespace HireMe.PaymentReference.Tests;

public class PaymentReferencesTests
{
    [Theory]
    [InlineData(42, "+++000/0000/04242+++")]
    [InlineData(97, "+++000/0000/09797+++")] // the remainder is 0, so we write 97
    [InlineData(1234567890, "+++123/4567/89002+++")]
    public void Creates_the_reference_of_an_invoice(long invoiceNumber, string expected)
        => Assert.Equal(expected, PaymentReferences.Create(invoiceNumber));

    [Fact]
    public void Accepts_a_correct_reference() => Assert.True(PaymentReferences.IsValid("+++123/4567/89002+++"));

    [Fact]
    public void Refuses_a_reference_with_one_wrong_digit() => Assert.False(PaymentReferences.IsValid("+++123/4567/89003+++"));

    [Fact]
    public void Refuses_an_invoice_number_that_is_too_long()
        => Assert.Throws<ArgumentException>(() => PaymentReferences.Create(10_000_000_000));
}
