namespace Thinkschool.Day1.Piece4.Corrected.Services;

public interface ICurrencyConverter
{
    decimal ConvertFromUsd(decimal amount, string currency);
}
