namespace Thinkschool.Day1.Piece5.Claude.Rules;

/// <summary>
/// A single request-level check. Return an error message, or null when the request passes.
/// To add a rule: create a class implementing this interface and register it in AddOrderServices.
/// </summary>
public interface IOrderValidationRule
{
    string? Validate(CreateOrderRequest request);
}

public sealed class CustomerEmailRule : IOrderValidationRule
{
    public string? Validate(CreateOrderRequest request) =>
        string.IsNullOrWhiteSpace(request.CustomerEmail) ? "Customer email is required." : null;
}

public sealed class ItemsRule : IOrderValidationRule
{
    private const int MaxItems = 100;
    private const int MaxUnitsPerLine = 50;

    public string? Validate(CreateOrderRequest request)
    {
        var items = request.Items;

        if (items == null || items.Count == 0) return "At least one item is required.";
        if (items.Count > MaxItems) return "Too many items.";
        if (items.Any(i => i == null)) return "An item is missing.";
        if (items.Any(i => i.ProductId <= 0 || i.Quantity <= 0)) return "Product and quantity must be positive.";
        if (items.Any(i => i.Quantity > MaxUnitsPerLine)) return $"A line cannot contain more than {MaxUnitsPerLine} units.";

        return null;
    }
}

public sealed class ShippingAddressRule : IOrderValidationRule
{
    public string? Validate(CreateOrderRequest request) =>
        string.IsNullOrWhiteSpace(request.ShippingAddress) ? "Shipping address is required." : null;
}

public sealed class CurrencyRule : IOrderValidationRule
{
    public string? Validate(CreateOrderRequest request) =>
        request.Currency != null && Currencies.Rates.ContainsKey(request.Currency) ? null : "Unsupported currency.";
}

public sealed class CustomerNameRule : IOrderValidationRule
{
    public string? Validate(CreateOrderRequest request)
    {
        var length = request.CustomerName?.Trim().Length ?? 0;
        return length is < 2 or > 120 ? "Customer name is invalid." : null;
    }
}
