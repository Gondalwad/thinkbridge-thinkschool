
namespace Thinkschool.Day1.Piece4.Corrected.Services;

public sealed class OrderService(
    IOrderRepository repository,
    ICurrencyConverter currencyConverter) : IOrderService
{
    public async Task<OrderCreationResult> CreateAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var email = request.CustomerEmail.Trim().ToLowerInvariant();
        var customer = await repository.FindCustomerByEmailAsync(email, cancellationToken);

        if (customer is not null && !customer.IsActive)
        {
            return new OrderCreationResult.Conflict(
                new OrderErrorResponse("The customer account is inactive."));
        }

        customer ??= new Customer
        {
            Email = email,
            Name = request.CustomerName.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        Coupon? coupon = null;
        if (!string.IsNullOrWhiteSpace(request.PromotionCode))
        {
            coupon = await repository.FindCouponByCodeAsync(
                request.PromotionCode.Trim(),
                cancellationToken);

            if (coupon is null)
            {
                return new OrderCreationResult.Invalid(
                    new OrderErrorResponse("The promotion code is invalid."));
            }

            if (coupon.ExpiresAt < DateTime.UtcNow || coupon.UsesRemaining <= 0)
            {
                return new OrderCreationResult.Conflict(
                    new OrderErrorResponse("The promotion is expired or has no uses remaining."));
            }
        }

        var productIds = request.Items
            .Select(item => item.ProductId)
            .Distinct()
            .ToArray();
        var products = await repository.FindProductsByIdsAsync(
            productIds,
            cancellationToken);
        var itemIssues = new List<OrderItemIssue>();
        var missingProductFound = false;

        for (var index = 0; index < request.Items.Count; index++)
        {
            var item = request.Items[index];
            if (!products.TryGetValue(item.ProductId, out var product))
            {
                missingProductFound = true;
                itemIssues.Add(new OrderItemIssue(
                    index + 1,
                    item.ProductId,
                    $"Product {item.ProductId} was not found."));
            }
            else if (!product.IsAvailable)
            {
                itemIssues.Add(new OrderItemIssue(
                    index + 1,
                    item.ProductId,
                    $"{product.Name} is unavailable."));
            }
        }

        foreach (var group in request.Items
                     .Select((item, index) => (Item: item, Index: index))
                     .GroupBy(entry => entry.Item.ProductId))
        {
            if (!products.TryGetValue(group.Key, out var product))
            {
                continue;
            }

            var requestedQuantity = group.Sum(entry => entry.Item.Quantity);
            if (product.Stock < requestedQuantity)
            {
                foreach (var entry in group)
                {
                    itemIssues.Add(new OrderItemIssue(
                        entry.Index + 1,
                        entry.Item.ProductId,
                        $"Insufficient stock for {product.Name}; " +
                        $"{requestedQuantity} units were requested."));
                }
            }
        }

        if (itemIssues.Count > 0)
        {
            var error = new OrderErrorResponse(
                "One or more order items cannot be fulfilled.",
                itemIssues);

            return missingProductFound
                ? new OrderCreationResult.NotFound(error)
                : new OrderCreationResult.Conflict(error);
        }

        var subtotalInUsd = 0m;
        var lines = new List<OrderLine>();
        var responseItems = new List<OrderItemResponse>();
        foreach (var item in request.Items)
        {
            var product = products[item.ProductId];
            var unitPriceInUsd = product.Price * (item.Quantity >= 10 ? 0.95m : 1m);
            var lineTotalInUsd = unitPriceInUsd * item.Quantity;
            subtotalInUsd += lineTotalInUsd;

            var unitPrice = currencyConverter.ConvertFromUsd(unitPriceInUsd, request.Currency);
            var lineTotal = currencyConverter.ConvertFromUsd(lineTotalInUsd, request.Currency);
            lines.Add(new OrderLine
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Quantity = item.Quantity,
                UnitPrice = unitPrice,
                LineTotal = lineTotal
            });
            responseItems.Add(new OrderItemResponse(
                product.Id, product.Name, item.Quantity, unitPrice, lineTotal));
        }

        var discountInUsd = coupon is null
            ? 0m
            : coupon.DiscountPercent > 0
                ? subtotalInUsd * coupon.DiscountPercent / 100m
                : Math.Min(coupon.DiscountAmount, subtotalInUsd);
        discountInUsd = Math.Min(discountInUsd, subtotalInUsd);

        var discountedSubtotalInUsd = Math.Max(0m, subtotalInUsd - discountInUsd);
        var shippingInUsd = request.PriorityShipping
            ? 19.99m
            : discountedSubtotalInUsd < 75m ? 7.99m : 0m;
        var taxInUsd = discountedSubtotalInUsd * 0.0825m;

        var subtotal = currencyConverter.ConvertFromUsd(subtotalInUsd, request.Currency);
        var discount = currencyConverter.ConvertFromUsd(discountInUsd, request.Currency);
        var shipping = currencyConverter.ConvertFromUsd(shippingInUsd, request.Currency);
        var tax = currencyConverter.ConvertFromUsd(taxInUsd, request.Currency);
        var order = new Order
        {
            Customer = customer,
            CustomerEmail = email,
            CustomerName = customer.Name,
            ShippingAddress = request.ShippingAddress.Trim(),
            Notes = request.Notes,
            Currency = request.Currency,
            Status = "Pending",
            PaymentReference = request.PaymentReference,
            Subtotal = subtotal,
            Discount = discount,
            Shipping = shipping,
            Tax = tax,
            Total = subtotal + shipping + tax - discount,
            CreatedAt = DateTime.UtcNow,
            Lines = lines
        };

        foreach (var group in request.Items.GroupBy(item => item.ProductId))
        {
            products[group.Key].Stock -= group.Sum(item => item.Quantity);
            products[group.Key].UpdatedAt = DateTime.UtcNow;
        }

        if (coupon is not null)
        {
            coupon.UsesRemaining--;
            coupon.LastUsedAt = DateTime.UtcNow;
        }

        order = await repository.AddOrderAsync(order, cancellationToken);
        var response = new OrderResponse(
            order.Id,
            order.Status,
            order.CustomerName,
            order.CustomerEmail,
            order.Currency,
            order.Subtotal,
            order.Discount,
            order.Shipping,
            order.Tax,
            order.Total,
            responseItems,
            new DateTimeOffset(order.CreatedAt, TimeSpan.Zero));

        return new OrderCreationResult.Success(response);
    }
}
