using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Thinkschool.Day1.Piece5.Claude.Rules;

namespace Thinkschool.Day1.Piece5.Claude;

public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/orders", (
            CreateOrderRequest request,
            OrderService service,
            HttpContext context,
            CancellationToken ct) =>
            service.CreateOrderAsync(
                request,
                context.User.Identity?.Name,
                context.Connection.RemoteIpAddress?.ToString(),
                ct));
    }

    /// <summary>
    /// Registers the order service and its rules. To add a rule, add one line here.
    /// Rules run in the order they are registered.
    /// </summary>
    public static IServiceCollection AddOrderServices(this IServiceCollection services)
    {
        services.AddSingleton<IOrderValidationRule, CustomerEmailRule>();
        services.AddSingleton<IOrderValidationRule, ItemsRule>();
        services.AddSingleton<IOrderValidationRule, ShippingAddressRule>();
        services.AddSingleton<IOrderValidationRule, CurrencyRule>();
        services.AddSingleton<IOrderValidationRule, CustomerNameRule>();

        // Order matters: shipping and tax are based on the discounted subtotal.
        services.AddSingleton<IPricingRule, BulkQuantityDiscountRule>();
        services.AddSingleton<IPricingRule, CouponDiscountRule>();
        services.AddSingleton<IPricingRule, ShippingRule>();
        services.AddSingleton<IPricingRule, TaxRule>();

        services.AddScoped<OrderService>();
        return services;
    }
}
