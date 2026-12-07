namespace Thinkschool.Day1.Piece4.Corrected.Models;

public sealed record OrderItemResponse(
    int ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public sealed record OrderResponse(
    int Id,
    string Status,
    string CustomerName,
    string CustomerEmail,
    string Currency,
    decimal Subtotal,
    decimal Discount,
    decimal Shipping,
    decimal Tax,
    decimal Total,
    IReadOnlyList<OrderItemResponse> Items,
    DateTimeOffset CreatedAt);

public sealed record OrderItemIssue(int ItemNumber, int ProductId, string Message);

public sealed record OrderErrorResponse(
    string Message,
    IReadOnlyList<OrderItemIssue>? ItemErrors = null);

public abstract record OrderCreationResult
{
    public sealed record Success(OrderResponse Response) : OrderCreationResult;
    public sealed record Invalid(OrderErrorResponse Error) : OrderCreationResult;
    public sealed record NotFound(OrderErrorResponse Error) : OrderCreationResult;
    public sealed record Conflict(OrderErrorResponse Error) : OrderCreationResult;
}
