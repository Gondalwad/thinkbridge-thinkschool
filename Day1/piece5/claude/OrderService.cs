using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Thinkschool.Day1.Piece5.Claude.Rules;

namespace Thinkschool.Day1.Piece5.Claude;

/// <summary>
/// Creates orders. Business rules are injected, so adding a validation or pricing rule
/// never requires changing this class.
/// </summary>
public sealed class OrderService(
    OrdersDbContext db,
    IEnumerable<IOrderValidationRule> validationRules,
    IEnumerable<IPricingRule> pricingRules,
    ILogger<OrderService> logger)
{
    public async Task<IResult> CreateOrderAsync(
        CreateOrderRequest request, string? userName, string? clientIp, CancellationToken ct)
    {
        var startedAt = DateTime.UtcNow;

        // 1. Request validation (strategy rules, first failure wins).
        var error = validationRules.Select(r => r.Validate(request)).FirstOrDefault(e => e != null);
        if (error != null) return BadRequest(error);

        var email = request.CustomerEmail!.Trim().ToLowerInvariant();
        var customerName = request.CustomerName!.Trim();

        // 2. Checks that need the database.
        var customer = await db.Customers.FirstOrDefaultAsync(x => x.Email.ToLower() == email, ct);
        if (customer is { IsActive: false }) return BadRequest("Customer account is inactive.");

        Coupon? coupon = null;
        if (!string.IsNullOrWhiteSpace(request.PromotionCode))
        {
            var code = request.PromotionCode.ToUpperInvariant();
            coupon = await db.Coupons.FirstOrDefaultAsync(x => x.Code.ToUpper() == code, ct);
            if (coupon == null) return BadRequest("Invalid promotion code.");
            if (coupon.ExpiresAt < DateTime.UtcNow || coupon.UsesRemaining <= 0)
                return BadRequest("Promotion is unavailable.");
        }

        // 3. Build order lines and reserve stock.
        var productIds = request.Items!.Select(i => i.ProductId).Distinct().ToList();
        var products = await db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var errors = new List<string>();
        var lines = new List<OrderLine>();
        foreach (var item in request.Items!)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
            {
                errors.Add($"Product {item.ProductId} was not found.");
                continue;
            }
            if (!product.IsAvailable)
            {
                errors.Add($"{product.Name} is unavailable.");
                continue;
            }
            if (product.Stock < item.Quantity)
            {
                errors.Add($"Insufficient stock for {product.Name}.");
                continue;
            }

            lines.Add(new OrderLine
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Quantity = item.Quantity,
                UnitPrice = product.Price,
                LineTotal = product.Price * item.Quantity
            });
            product.Stock -= item.Quantity;
            product.UpdatedAt = DateTime.UtcNow;
        }

        if (errors.Count > 0)
            return Results.BadRequest(new { Message = "Some items could not be ordered.", Errors = errors });

        // 4. Pricing (strategy rules, in registration order), then currency conversion.
        var pricing = new PricingContext(request, coupon, lines);
        foreach (var rule in pricingRules) rule.Apply(pricing);

        var rate = Currencies.Rates[request.Currency!];
        var subtotal = pricing.Subtotal * rate;
        var discount = pricing.Discount * rate;
        var shipping = pricing.Shipping * rate;
        var tax = pricing.Tax * rate;
        var total = pricing.Total * rate;

        // 5. Persist customer, order and coupon usage atomically.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        if (customer == null)
        {
            customer = new Customer
            {
                Email = email,
                Name = customerName,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                LastSeenFrom = clientIp
            };
            db.Customers.Add(customer);
            await db.SaveChangesAsync(ct);
        }

        if (coupon != null)
        {
            coupon.UsesRemaining--;
            coupon.LastUsedAt = DateTime.UtcNow;
        }

        var order = new Order
        {
            CustomerId = customer.Id,
            CustomerEmail = email,
            CustomerName = customerName,
            ShippingAddress = request.ShippingAddress,
            Notes = request.Notes,
            Currency = request.Currency,
            Status = "Pending",
            PaymentReference = request.PaymentReference,
            Subtotal = subtotal,
            Discount = discount,
            Shipping = shipping,
            Tax = tax,
            Total = total,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userName,
            Lines = lines
        };
        db.Orders.Add(order);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        logger.LogInformation("Order {OrderId} created for {Email}", order.Id, email);

        return Results.Created($"/api/orders/{order.Id}", new
        {
            order.Id,
            order.Status,
            Customer = customer.Name,
            customer.Email,
            request.Currency,
            Subtotal = subtotal,
            Discount = discount,
            Shipping = shipping,
            Tax = tax,
            Total = total,
            Items = lines,
            order.CreatedAt,
            RequestedAt = startedAt,
            RequestedBy = userName,
            request.Notes
        });
    }

    private static IResult BadRequest(string message) => Results.BadRequest(new { Message = message });
}
