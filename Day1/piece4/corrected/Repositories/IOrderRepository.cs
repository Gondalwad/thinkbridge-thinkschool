
namespace Thinkschool.Day1.Piece4.Corrected.Repositories;

public interface IOrderRepository
{
    Task<Customer?> FindCustomerByEmailAsync(string email, CancellationToken cancellationToken);

    Task<Coupon?> FindCouponByCodeAsync(string code, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<int, Product>> FindProductsByIdsAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken);

    Task<Order> AddOrderAsync(Order order, CancellationToken cancellationToken);
}
