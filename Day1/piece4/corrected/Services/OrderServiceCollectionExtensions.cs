namespace Thinkschool.Day1.Piece4.Corrected.Services;

public static class OrderServiceCollectionExtensions
{
    public static IServiceCollection AddOrderApplication(this IServiceCollection services)
    {
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddSingleton<ICurrencyConverter, CurrencyConverter>();
        return services;
    }
}
