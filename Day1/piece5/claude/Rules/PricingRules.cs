namespace Thinkschool.Day1.Piece5.Claude.Rules;

/// <summary>
/// Running totals that pricing rules read and update. All amounts are in USD;
/// the service converts to the order currency after every rule has run.
/// </summary>
public sealed class PricingContext(CreateOrderRequest request, Coupon? coupon, List<OrderLine> lines)
{
    public CreateOrderRequest Request { get; } = request;
    public Coupon? Coupon { get; } = coupon;
    public List<OrderLine> Lines { get; } = lines;

    public decimal Subtotal => Lines.Sum(l => l.LineTotal);
    public decimal Discount { get; set; }
    public decimal DiscountedSubtotal => Subtotal - Discount;
    public decimal Shipping { get; set; }
    public decimal Tax { get; set; }
    public decimal Total => DiscountedSubtotal + Shipping + Tax;
}

/// <summary>
/// One step of the price calculation. Rules run in registration order,
/// so register a rule after the rules whose results it depends on.
/// </summary>
public interface IPricingRule
{
    void Apply(PricingContext context);
}

/// <summary>5% off the unit price for lines with 10 or more units.</summary>
public sealed class BulkQuantityDiscountRule : IPricingRule
{
    public void Apply(PricingContext context)
    {
        foreach (var line in context.Lines.Where(l => l.Quantity >= 10))
        {
            line.UnitPrice *= 0.95m;
            line.LineTotal = line.UnitPrice * line.Quantity;
        }
    }
}

/// <summary>Applies the coupon as a percentage or fixed amount, never more than the subtotal.</summary>
public sealed class CouponDiscountRule : IPricingRule
{
    public void Apply(PricingContext context)
    {
        var coupon = context.Coupon;
        if (coupon == null) return;

        var discount = coupon.DiscountPercent > 0
            ? context.Subtotal * coupon.DiscountPercent / 100m
            : coupon.DiscountAmount;

        context.Discount = Math.Min(discount, context.Subtotal);
    }
}

/// <summary>Priority costs 19.99; otherwise free over 75, else 7.99.</summary>
public sealed class ShippingRule : IPricingRule
{
    public void Apply(PricingContext context)
    {
        if (context.Request.PriorityShipping) context.Shipping = 19.99m;
        else if (context.DiscountedSubtotal < 75m) context.Shipping = 7.99m;
    }
}

/// <summary>8.25% tax on the discounted subtotal.</summary>
public sealed class TaxRule : IPricingRule
{
    public void Apply(PricingContext context) => context.Tax = context.DiscountedSubtotal * 0.0825m;
}

/// <summary>Supported currencies and their rate from USD. Add a currency here.</summary>
public static class Currencies
{
    public static readonly IReadOnlyDictionary<string, decimal> Rates = new Dictionary<string, decimal>
    {
        ["USD"] = 1m,
        ["EUR"] = 0.92m,
        ["GBP"] = 0.79m,
    };
}
