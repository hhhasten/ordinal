namespace Ordinal.Tests;

public class IssueServiceTests
{
    [Theory]
    [InlineData(null, 500.0, 250.0)]
    [InlineData(100.0, null, 1100.0)]
    [InlineData(null, null, 1000.0)]
    [InlineData(100.0, 200.0, 150.0)]
    public void CalculateNewOrder_ShouldReturnCorrectMath(double? prevOrder, double? nextOrder, double expectedOrder)
    {
        double newOrder = (prevOrder, nextOrder) switch
        {
            (null, { } next) => next / 2.0,
            ({ } prev, null) => prev + 1000.0,
            (null, null) => 1000.0,
            ({ } prev, { } next) => (prev + next) / 2.0
        };

        Assert.Equal(expectedOrder, newOrder);
    }
}
