namespace Thinkschool.Day1.Piece4.Corrected.Services;

public sealed class CurrencyConverter : ICurrencyConverter
{
    public decimal ConvertFromUsd(decimal amount, string currency)
    {
        var rate = currency switch
        {
            "USD" => 1m,
            "EUR" => 0.92m,
            "GBP" => 0.79m,
            _ => throw new ArgumentOutOfRangeException(nameof(currency))
        };

        return decimal.Round(amount * rate, 2, MidpointRounding.AwayFromZero);
    }
}
