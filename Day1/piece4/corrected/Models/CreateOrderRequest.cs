namespace Thinkschool.Day1.Piece4.Corrected.Models;

public sealed class CreateOrderRequest
{
    [Required, EmailAddress, StringLength(250)]
    public string CustomerEmail { get; init; } = string.Empty;

    [Required, StringLength(120, MinimumLength = 2)]
    public string CustomerName { get; init; } = string.Empty;

    [Required, MinLength(1), MaxLength(100)]
    public List<CreateOrderItemRequest> Items { get; init; } = [];

    [Required, StringLength(400)]
    public string ShippingAddress { get; init; } = string.Empty;

    [Required, RegularExpression("^(USD|EUR|GBP)$")]
    public string Currency { get; init; } = "USD";

    [StringLength(50)]
    public string? PromotionCode { get; init; }

    [StringLength(100)]
    public string? PaymentReference { get; init; }

    public bool PriorityShipping { get; init; }
    public string? Notes { get; init; }
}

public sealed class CreateOrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; init; }

    [Range(1, 50)]
    public int Quantity { get; init; }
}
