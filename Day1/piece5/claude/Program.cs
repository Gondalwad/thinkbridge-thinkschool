using Microsoft.EntityFrameworkCore;
using Thinkschool.Day1.Piece5.Claude;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<OrdersDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Orders")));
builder.Services.AddOrderServices();

var app = builder.Build();

// Create the database and add sample data on first run.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
    db.Database.EnsureCreated();

    if (!db.Products.Any())
    {
        db.Products.AddRange(
            new Product { Name = "Keyboard", Price = 49.99m, Stock = 100, IsAvailable = true, UpdatedAt = DateTime.UtcNow },
            new Product { Name = "Mouse", Price = 19.99m, Stock = 200, IsAvailable = true, UpdatedAt = DateTime.UtcNow },
            new Product { Name = "Monitor", Price = 199.00m, Stock = 5, IsAvailable = true, UpdatedAt = DateTime.UtcNow },
            new Product { Name = "Webcam", Price = 59.00m, Stock = 0, IsAvailable = false, UpdatedAt = DateTime.UtcNow });

        db.Coupons.AddRange(
            new Coupon { Code = "SAVE10", DiscountPercent = 10, UsesRemaining = 100, ExpiresAt = DateTime.UtcNow.AddYears(1) },
            new Coupon { Code = "FLAT5", DiscountAmount = 5, UsesRemaining = 100, ExpiresAt = DateTime.UtcNow.AddYears(1) });

        db.SaveChanges();
    }
}

app.MapGet("/", () => "Orders API is running. POST /api/orders to create an order.");
app.MapOrderEndpoints();

app.Run();
