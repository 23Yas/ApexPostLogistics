namespace ApexPost.Tests;

using ApexPost.Core.Domain;

public sealed class DomainModelCoverageTests
{
    [Fact]
    public void StockItem_Remove_Decrements_WhenSufficient()
    {
        var item = new StockItem { QuantityOnHand = 10 };

        item.Remove(4);

        Assert.Equal(6, item.QuantityOnHand);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(11)]
    public void StockItem_Remove_Throws_WhenInvalid(int quantity)
    {
        var item = new StockItem { QuantityOnHand = 10 };

        Assert.Throws<DomainException>(() => item.Remove(quantity));
    }

    [Fact]
    public void StockItem_Add_Increments_WhenPositive()
    {
        var item = new StockItem { QuantityOnHand = 3 };

        item.Add(4);

        Assert.Equal(7, item.QuantityOnHand);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void StockItem_Add_Throws_WhenNotPositive(int quantity)
    {
        var item = new StockItem { QuantityOnHand = 3 };

        Assert.Throws<DomainException>(() => item.Add(quantity));
    }

    [Fact]
    public void StockItem_IsLow_ReflectsThreshold()
    {
        Assert.True(new StockItem { QuantityOnHand = 5, ReorderThreshold = 5 }.IsLow);
        Assert.False(new StockItem { QuantityOnHand = 6, ReorderThreshold = 5 }.IsLow);
    }

    [Fact]
    public void CounterTransaction_AddLine_Adds_WhenOpen()
    {
        var tx = new CounterTransaction();
        var line = new TransactionLine { Quantity = 2, UnitPrice = new Money(5m) };

        tx.AddLine(line);

        Assert.Single(tx.LineItems);
    }

    [Fact]
    public void CounterTransaction_AddLine_Throws_WhenClosed()
    {
        var tx = new CounterTransaction { Status = TransactionStatus.Paid };

        Assert.Throws<DomainException>(() => tx.AddLine(new TransactionLine { Quantity = 1 }));
    }

    [Fact]
    public void CounterTransaction_AddLine_Throws_WhenQuantityInvalid()
    {
        var tx = new CounterTransaction();

        Assert.Throws<DomainException>(() => tx.AddLine(new TransactionLine { Quantity = 0 }));
    }

    [Theory]
    [InlineData(1500.01, true)]
    [InlineData(1500, false)]
    [InlineData(10, false)]
    public void MoneyOrder_NeedsIdentityVerification_UsesThreshold(double amount, bool expected)
    {
        var order = new MoneyOrder { Amount = new Money((decimal)amount) };

        Assert.Equal(expected, order.NeedsIdentityVerification());
    }

    [Fact]
    public void TransactionLine_ComputedFlags_ReflectContents()
    {
        var retail = new TransactionLine { ProductSku = new Sku("SKU-1") };
        var service = new TransactionLine { ServiceCode = "SHIP-EXP" };
        var empty = new TransactionLine();

        Assert.True(retail.IsRetailItem);
        Assert.False(retail.IsService);
        Assert.True(service.IsService);
        Assert.False(service.IsRetailItem);
        Assert.False(empty.IsRetailItem);
        Assert.False(empty.IsService);
    }

    [Fact]
    public void Money_Operators_AndRounding_Behave()
    {
        Money a = 10.005m;
        Money b = 2m;

        Assert.Equal(12.01m, (a + b).Rounded);
        Assert.Equal(8.01m, (a - b).Rounded);
        Assert.Equal(20.01m, (a * 2m).Rounded);
        Assert.Equal(4.00m, (a / 2.5m).Rounded);
        Assert.Equal(Money.Zero.Amount, Money.Zero.Amount);
    }

    [Fact]
    public void Weight_Rounding_Behaves()
    {
        Weight w = 1.234m;

        Assert.Equal(1.23m, w.RoundedKg);
        Assert.Equal(1.234m, (decimal)w);
    }

    [Fact]
    public void Address_Summary_FormatsParts()
    {
        var address = new Address("1 High St", "Leeds", "LS1 1AA");

        Assert.Equal("1 High St, Leeds LS1 1AA", address.Summary);
    }
}
