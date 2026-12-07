namespace Thinkschool.Day1.Piece4.Corrected.Repositories;

public sealed class OrderRepository(OrdersDbContext db) : IOrderRepository
{
    public Task<Customer?> FindCustomerByEmailAsync(
        string email,
        CancellationToken cancellationToken) =>
        db.Customers.FirstOrDefaultAsync(
            customer => customer.Email.ToLower() == email,
            cancellationToken);

    public Task<Coupon?> FindCouponByCodeAsync(
        string code,
        CancellationToken cancellationToken) =>
        db.Coupons.FirstOrDefaultAsync(
            coupon => coupon.Code.ToUpper() == code.ToUpper(),
            cancellationToken);

    public async Task<IReadOnlyictionary<int, Product>> FindProductsByIdsAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken)
    {
        var products = await db.Products
            .Where(product => productIds.Contains(product.Id))
            .ToListAsync(cancellationToken);

        return products.ToDictionary(product => product.Id);
    }

    public async Task<Order> AddOrderAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return order;
    }
}
