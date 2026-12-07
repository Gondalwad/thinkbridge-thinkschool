namespace Thinkschool.Day1.Piece4.Corrected.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(IOrderService orderService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OrderErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OrderErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OrderErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> Create(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await orderService.CreateAsync(request, cancellationToken);

        return result switch
        {
            OrderCreationResult.Success success =>
                Created($"/api/orders/{success.Response.Id}", success.Response),
            OrderCreationResult.Invalid invalid => BadRequest(invalid.Error),
            OrderCreationResult.NotFound missing => NotFound(missing.Error),
            OrderCreationResult.Conflict conflict => Conflict(conflict.Error),
            _ => throw new InvalidOperationException("Unknown order creation result.")
        };
    }
}
