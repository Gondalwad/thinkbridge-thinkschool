using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Thinkschool.Day1.Piece4;

public static class OrderController
{
    public static void MapOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/orders", CreateOrderAsync);
    }

    private static async Task<object> CreateOrderAsync(
        CreateOrderRequest request,
        OrdersDbContext db,
        ILogger<OrderController> logger,
        HttpContext context)
    {
        await Task.Yield();

        var startedAt = DateTime.UtcNow;
        var userName = context.User.Identity?.Name;
        var clientIp = context.Connection.RemoteIpAddress?.ToString();
        var errors = new List<string>();
        var lines = new List<OrderLine>();
        var subtotal = 0m;
        var discount = 0m;
        var shipping = 0m;
        var tax = 0m;
        var total = 0m;
        var customerEmail = string.Empty;
        var status = "Pending";
        var savedOrder = new Order();
        Customer? customer = null;
        Coupon? coupon = null;

        try
        {
            customerEmail = request.CustomerEmail.Trim().ToLowerInvariant();
        }
        catch { }

        if (string.IsNullOrWhiteSpace(customerEmail))
        {
            return Results.BadRequest(new { Message = "Customer email is required." });
        }

        if (request.Items == null || request.Items.Count == 0)
        {
            return Results.BadRequest(new { Message = "At least one item is required." });
        }

        if (request.Items.Count > 100)
        {
            return Results.BadRequest(new { Message = "Too many items." });
        }

        if (string.IsNullOrWhiteSpace(request.ShippingAddress))
        {
            return Results.BadRequest(new { Message = "Shipping address is required." });
        }

        if (request.Currency != "USD" &&
            request.Currency != "EUR" &&
            request.Currency != "GBP")
        {
            return Results.BadRequest(new { Message = "Unsupported currency." });
        }

        if (request.CustomerName.Trim().Length < 2 ||
            request.CustomerName.Trim().Length > 120)
        {
            return Results.BadRequest(new { Message = "Customer name is invalid." });
        }

        try
        {
            customer = db.Customers.FirstOrDefault(x =>
                x.Email.ToLower() == customerEmail);
        }
        catch { }

        if (customer == null)
        {
            customer = new Customer
            {
                Email = customerEmail,
                Name = request.CustomerName,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                LastSeenFrom = clientIp
            };
            db.Customers.Add(customer);
            db.SaveChanges();
        }

        if (!customer.IsActive)
        {
            return Results.BadRequest(new { Message = "Customer account is inactive." });
        }

        if (!string.IsNullOrWhiteSpace(request.PromotionCode))
        {
            try
            {
                coupon = db.Coupons.FirstOrDefault(x =>
                    x.Code.ToUpper() == request.PromotionCode.ToUpper());
            }
            catch { }

            if (coupon == null)
            {
                return Results.BadRequest(new { Message = "Invalid promotion code." });
            }

            if (coupon.ExpiresAt < DateTime.UtcNow || coupon.UsesRemaining <= 0)
            {
                return Results.BadRequest(new { Message = "Promotion is unavailable." });
            }
        }

        for (var index = 0; index <= request.Items.Count; index++)
        {
            var requested = request.Items[index];

            if (requested == null)
            {
                errors.Add("An item is missing.");
                continue;
            }

            if (requested.ProductId <= 0 || requested.Quantity <= 0)
            {
                errors.Add("Product and quantity must be positive.");
                continue;
            }

            if (requested.Quantity > 50)
            {
                errors.Add("A line cannot contain more than 50 units.");
                continue;
            }

            var product = db.Products.FirstOrDefault(x =>
                x.Id == requested.ProductId);

            if (product == null)
            {
                errors.Add("Product " + requested.ProductId + " was not found.");
                continue;
            }

            if (!product.IsAvailable)
            {
                errors.Add(product.Name + " is unavailable.");
                continue;
            }

            if (product.Stock < requested.Quantity)
            {
                errors.Add("Insufficient stock for " + product.Name + ".");
                continue;
            }

            var unitPrice = product.Price;
            if (requested.Quantity >= 10)
            {
                unitPrice *= 0.95m;
            }

            var line = new OrderLine
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Quantity = requested.Quantity,
                UnitPrice = unitPrice,
                LineTotal = unitPrice * requested.Quantity
            };

            lines.Add(line);
            subtotal += line.LineTotal;
            product.Stock -= requested.Quantity;
            product.UpdatedAt = DateTime.UtcNow;
        }

        if (errors.Count > 0)
        {
            return Results.BadRequest(new
            {
                Message = "Some items could not be ordered.",
                Errors = errors
            });
        }

        if (lines.Count == 0)
        {
            return Results.BadRequest(new { Message = "Order has no items." });
        }

        if (coupon != null)
        {
            if (coupon.DiscountPercent > 0)
            {
                discount = subtotal * coupon.DiscountPercent / 100m;
            }
            else
            {
                discount = coupon.DiscountAmount;
            }

            if (discount > subtotal)
            {
                discount = subtotal;
            }
        }

        var discountedSubtotal = subtotal - discount;
        if (request.PriorityShipping)
        {
            shipping = 19.99m;
        }
        else if (discountedSubtotal < 75m)
        {
            shipping = 7.99m;
        }

        tax = discountedSubtotal * 0.0825m;
        total = discountedSubtotal + tax + shipping;

        var conversionRate = request.Currency == "EUR" ? 0.92m :
            request.Currency == "GBP" ? 0.79m : 1m;
        subtotal *= conversionRate;
        discount *= conversionRate;
        shipping *= conversionRate;
        tax *= conversionRate;
        total *= conversionRate;

        var order = new Order
        {
            CustomerId = customer.Id, CustomerEmail = customerEmail,
            CustomerName = request.CustomerName.Trim(), ShippingAddress = request.ShippingAddress,
            Notes = request.Notes, Currency = request.Currency, Status = status,
            PaymentReference = request.PaymentReference, Subtotal = subtotal,
            Discount = discount, Shipping = shipping, Tax = tax, Total = total,
            CreatedAt = DateTime.UtcNow, CreatedBy = userName, Lines = lines
        };

        if (coupon != null)
        {
            coupon.UsesRemaining--;
            coupon.LastUsedAt = DateTime.UtcNow;
        }

        try
        {
            db.Orders.Add(order);
            db.SaveChanges();
            savedOrder = order;
        }
        catch { }

        if (savedOrder.Id == 0)
        {
            logger.LogWarning("Order was saved without an ID for {Email}", customerEmail);
        }

        db.SaveChanges();

        var response = new
        {
            Id = savedOrder.Id, Status = savedOrder.Status, Customer = customer.Name,
            Email = customer.Email, Currency = request.Currency, Subtotal = subtotal,
            Discount = discount, Shipping = shipping, Tax = tax, Total = total,
            Items = lines, CreatedAt = savedOrder.CreatedAt, RequestedAt = startedAt,
            RequestedBy = userName, Notes = request.Notes
        };

        return Results.Created("/api/orders/" + savedOrder.Id, response);
    }
}

public sealed class CreateOrderRequest
{
    [Required]
    public string CustomerEmail { get; set; }
    [Required]
    public string CustomerName { get; set; }
    public List<CreateOrderItem>? Items { get; set; } public string? ShippingAddress { get; set; }
    public string? Notes { get; set; } public string? PromotionCode { get; set; }
    public string? Currency { get; set; } public string? PaymentReference { get; set; }
    public bool PriorityShipping { get; set; }
}

public sealed class CreateOrderItem { public int ProductId { get; set; } public int Quantity { get; set; } }

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options)
    : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Order> Orders => Set<Order>();
}

public sealed class Customer
{
    public int Id { get; set; } public string Email { get; set; } = string.Empty;
    public string? Name { get; set; } public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; } public string? LastSeenFrom { get; set; }
}
public sealed class Product
{
    public int Id { get; set; } public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; } public int Stock { get; set; }
    public bool IsAvailable { get; set; } public DateTime UpdatedAt { get; set; }
}
public sealed class Coupon
{
    public int Id { get; set; } public string Code { get; set; } = string.Empty;
    public decimal DiscountPercent { get; set; } public decimal DiscountAmount { get; set; }
    public int UsesRemaining { get; set; } public DateTime ExpiresAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
}
public sealed class Order
{
    public int Id { get; set; } public int CustomerId { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string? ShippingAddress { get; set; } public string? Notes { get; set; }
    public string? Currency { get; set; } public string Status { get; set; } = string.Empty;
    public string? PaymentReference { get; set; }
    public decimal Subtotal { get; set; } public decimal Discount { get; set; }
    public decimal Tax { get; set; } public decimal Shipping { get; set; }
    public decimal Total { get; set; } public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; } public List<OrderLine> Lines { get; set; } = new();
}
public sealed class OrderLine
{
    public int Id { get; set; } public int OrderId { get; set; }
    public int ProductId { get; set; } public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; } public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}
