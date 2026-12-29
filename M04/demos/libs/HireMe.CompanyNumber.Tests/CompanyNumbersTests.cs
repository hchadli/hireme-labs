namespace HireMe.CompanyNumber.Tests;

public class CompanyNumbersTests
{
    [Theory]
    [InlineData("0123456749")]
    [InlineData("0123.456.749")]
    [InlineData("BE 0123.456.749")]
    public void Accepts_a_correct_number(string number) => Assert.True(CompanyNumbers.IsValid(number));

    [Theory]
    [InlineData("0123.456.748")] // one wrong digit
    [InlineData("0123.456")]     // too short
    [InlineData("2123.456.749")] // must start with 0 or 1
    [InlineData("")]
    public void Refuses_a_wrong_number(string number) => Assert.False(CompanyNumbers.IsValid(number));
}
