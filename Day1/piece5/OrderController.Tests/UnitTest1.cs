using System.Collections.Generic;
using Thinkschool.Day1.Piece5.Claude;
using Thinkschool.Day1.Piece5.Claude.Rules;
using Xunit;

namespace OrderController.Tests;

public class UnitTest1
{
    // Test: validation rejects orders with negative quantity
    [Fact]
    public void Validate_NegativeQuantity_ReturnsError()
    {
        // Arrange
        var rule = new ItemsRule();

        var request = new CreateOrderRequest
        {
            Items = new List<CreateOrderItem>
            {
                new CreateOrderItem
                {
                    ProductId = 1,
                    Quantity = -1
                }
            }
        };

        // Act
        var result = rule.Validate(request);

        // Assert
        Assert.Equal(
            "Product and quantity must be positive.",
            result);
    }
    
    // Test: validation accepts orders with positive quantity
    [Fact]
    public void Validate_PositiveQuantity_ReturnsSuccess()
    {
        // Arrange
        var rule = new ItemsRule();

        var request = new CreateOrderRequest
        {
            Items = new List<CreateOrderItem>
            {
                new CreateOrderItem
                {
                    ProductId = 1,
                    Quantity = 1
                }
            }
        };

        // Act
        var result = rule.Validate(request);

        // Assert
        Assert.Null(result);
    }
}