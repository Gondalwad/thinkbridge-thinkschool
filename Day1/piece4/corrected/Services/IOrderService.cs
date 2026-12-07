namespace Thinkschool.Day1.Piece4.Corrected.Services;

public interface IOrderService
{
    Task<OrderCreationResult> CreateAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken);
}
