namespace Identity.Domain.Utils;

public static class NumericInputNormalizer
{
    public static string KeepDigits(string? value)
    {
        return string.IsNullOrEmpty(value)
            ? string.Empty
            : string.Concat(value.Where(character => character is >= '0' and <= '9'));
    }

    public static string? KeepDigitsOrNull(string? value)
    {
        var digits = KeepDigits(value);
        return digits.Length == 0 ? null : digits;
    }
}
