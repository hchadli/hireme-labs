namespace HireMe.CompanyNumber;

public static class CompanyNumbers
{
    // Valid when the last two digits are 97 minus (the first eight digits modulo 97).
    public static bool IsValid(string text)
    {
        string digits = new string(text.Where(char.IsAsciiDigit).ToArray());

        if (digits.Length != 10) return false;
        if (digits[0] != '0' && digits[0] != '1') return false;

        int number = int.Parse(digits.Substring(0, 8));
        int check = int.Parse(digits.Substring(8, 2));

        return check == 97 - number % 97;
    }
}
