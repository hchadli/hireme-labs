namespace HireMe.PaymentReference;

public static class PaymentReferences
{
    // Invoice 42 gives +++000/0000/04242+++ : ten digits, then two check digits.
    public static string Create(long invoiceNumber)
    {
        if (invoiceNumber < 1 || invoiceNumber > 9_999_999_999)
            throw new ArgumentException("An invoice number has 1 to 10 digits.");

        string digits = invoiceNumber.ToString("D10") + CheckDigits(invoiceNumber).ToString("D2");

        return $"+++{digits.Substring(0, 3)}/{digits.Substring(3, 4)}/{digits.Substring(7, 5)}+++";
    }

    public static bool IsValid(string text)
    {
        string digits = new string(text.Where(char.IsAsciiDigit).ToArray());
        if (digits.Length != 12) return false;

        long number = long.Parse(digits.Substring(0, 10));
        long check = long.Parse(digits.Substring(10, 2));

        return check == CheckDigits(number);
    }

    // The remainder after dividing by 97. A remainder of 0 is written 97.
    private static long CheckDigits(long number) => number % 97 == 0 ? 97 : number % 97;
}
