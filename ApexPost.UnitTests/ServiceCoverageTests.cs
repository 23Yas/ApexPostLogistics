namespace ApexPost.Tests;

using ApexPost.Core.Application.Interfaces;
using ApexPost.Core.Application.Services;
using ApexPost.Core.Domain;

public sealed class ServiceCoverageTests
{
    [Fact]
    public void PasswordHasher_Hash_CanBeVerified()
    {
        var hash = PasswordHasher.Hash("Sup3rSecret!");

        Assert.Equal(3, hash.Split(':', 3).Length);
        Assert.True(PasswordHasher.Verify("Sup3rSecret!", hash));
        Assert.False(PasswordHasher.Verify("wrong-password", hash));
    }

    [Fact]
    public void PasswordHasher_Verify_ReturnsFalse_ForMalformedInput()
    {
        Assert.False(PasswordHasher.Verify("password", null));
        Assert.False(PasswordHasher.Verify("password", "not-a-hash"));
        Assert.False(PasswordHasher.Verify("password", "abc:def"));
        Assert.False(PasswordHasher.Verify("   ", "100000:AAAA:BBBB"));
    }

    [Fact]
    public void PasswordHasher_Hash_Throws_OnEmptyPassword()
    {
        Assert.ThrowsAny<ArgumentException>(() => PasswordHasher.Hash(""));
        Assert.ThrowsAny<ArgumentException>(() => PasswordHasher.Hash("   "));
    }

    [Fact]
    public void PricingService_CalculateLineTotal_MultipliesByQuantity()
    {
        var service = new PricingService(new FixedRateProvider(1m));
        var line = new TransactionLine { UnitPrice = new Money(12.50m) };

        var total = service.CalculateLineTotal(line, 4);

        Assert.Equal(50.00m, total.Amount);
    }

    [Fact]
    public async Task PricingService_CalculateShippingAsync_ReturnsWeightTimesRate()
    {
        var service = new PricingService(new FixedRateProvider(4.25m));
        var quote = new ShippingQuote
        {
            Zone = "North",
            ServiceLevel = ServiceLevel.Express,
            Weight = new Weight(2m),
            IsLetter = false
        };

        var shipping = await service.CalculateShippingAsync(quote);

        Assert.Equal(8.50m, shipping.Amount);
    }

    [Theory]
    [InlineData(ServiceLevel.Standard, 20, true)]
    [InlineData(ServiceLevel.Standard, 20.01, false)]
    [InlineData(ServiceLevel.Express, 15, true)]
    [InlineData(ServiceLevel.Express, 15.01, false)]
    [InlineData(ServiceLevel.Registered, 10, true)]
    [InlineData(ServiceLevel.Registered, 10.01, false)]
    public void PricingService_IsParcelWithinWeightLimit_EnforcesServiceLimits(
        ServiceLevel level, double weightKg, bool expected)
    {
        var quote = new ShippingQuote { ServiceLevel = level, Weight = new Weight((decimal)weightKg) };

        Assert.Equal(expected, PricingService.IsParcelWithinWeightLimit(quote));
    }

    [Theory]
    [InlineData(TaxCategory.Standard, 15.00)]
    [InlineData(TaxCategory.Reduced, 5.00)]
    [InlineData(TaxCategory.Exempt, 0.00)]
    public void PricingService_CalculateTaxFor_AppliesCategoryRate(TaxCategory category, double expected)
    {
        var tax = PricingService.CalculateTaxFor(new Money(100m), category);

        Assert.Equal((decimal)expected, tax.Amount);
    }

    [Fact]
    public async Task IdentityVerificationService_RecordAsync_PersistsAndCommitsOnce()
    {
        var repo = new InMemoryIdentityVerificationRepository();
        var unitOfWork = new SpyUnitOfWork();
        var service = new IdentityVerificationService(repo, unitOfWork);
        var staffId = Guid.NewGuid();

        var result = await service.RecordAsync(
            new BranchCode("BR-001"), staffId, " Passport ", " ****1234 ");

        Assert.True(result.IsVerified);
        Assert.Equal("Passport", result.DocumentType);
        Assert.Equal("****1234", result.MaskedIdentifier);
        Assert.Equal(staffId, result.StaffId);
        Assert.Single(repo.Items);
        Assert.Equal(1, unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task IdentityVerificationService_RecordAsync_Throws_WhenDocumentTypeMissing()
    {
        var unitOfWork = new SpyUnitOfWork();
        var service = new IdentityVerificationService(new InMemoryIdentityVerificationRepository(), unitOfWork);

        await Assert.ThrowsAsync<DomainException>(() =>
            service.RecordAsync(new BranchCode("BR-001"), Guid.NewGuid(), "  ", "****1234"));

        Assert.Equal(0, unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task IdentityVerificationService_RecordAsync_Throws_WhenMaskedIdentifierMissing()
    {
        var unitOfWork = new SpyUnitOfWork();
        var service = new IdentityVerificationService(new InMemoryIdentityVerificationRepository(), unitOfWork);

        await Assert.ThrowsAsync<DomainException>(() =>
            service.RecordAsync(new BranchCode("BR-001"), Guid.NewGuid(), "Passport", ""));

        Assert.Equal(0, unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task CounterService_GetBranchAsync_ReturnsMatchingBranch()
    {
        var branch = new Branch { Code = new BranchCode("BR-001"), Name = "Head Office" };
        var service = new CounterService(
            new InMemoryBranchRepository(branch),
            new InMemoryStaffRepository(),
            new InMemoryStockRepository(),
            new InMemoryTransactionRepository());

        var result = await service.GetBranchAsync(new BranchCode("BR-001"));

        Assert.Same(branch, result);
    }

    [Fact]
    public async Task CounterService_GetStaffAsync_ReturnsMatchingStaff()
    {
        var staff = new Staff { Id = Guid.NewGuid(), Name = "Sam" };
        var service = new CounterService(
            new InMemoryBranchRepository(),
            new InMemoryStaffRepository(staff),
            new InMemoryStockRepository(),
            new InMemoryTransactionRepository());

        var result = await service.GetStaffAsync(staff.Id);

        Assert.Same(staff, result);
    }

    [Fact]
    public async Task CounterService_GetStocksAsync_FiltersByBranch()
    {
        var stocks = new InMemoryStockRepository();
        stocks.Items.Add(new StockItem { BranchCode = new BranchCode("BR-001"), ProductSku = new Sku("SKU-1") });
        stocks.Items.Add(new StockItem { BranchCode = new BranchCode("BR-002"), ProductSku = new Sku("SKU-2") });
        var service = new CounterService(
            new InMemoryBranchRepository(), new InMemoryStaffRepository(), stocks, new InMemoryTransactionRepository());

        var result = await service.GetStocksAsync(new BranchCode("BR-001"));

        Assert.Single(result);
        Assert.Equal(new Sku("SKU-1"), result.First().ProductSku);
    }

    [Fact]
    public async Task CounterService_GetTransactionsAsync_ReturnsBranchTransactions()
    {
        var transactions = new InMemoryTransactionRepository();
        transactions.Items.Add(new CounterTransaction { BranchCode = new BranchCode("BR-001") });
        transactions.Items.Add(new CounterTransaction { BranchCode = new BranchCode("BR-002") });
        var service = new CounterService(
            new InMemoryBranchRepository(), new InMemoryStaffRepository(), new InMemoryStockRepository(), transactions);

        var result = await service.GetTransactionsAsync(new BranchCode("BR-001"));

        Assert.Single(result);
        Assert.Equal(new BranchCode("BR-001"), result.First().BranchCode);
    }

    private sealed class FixedRateProvider : IShippingRateProvider
    {
        private readonly decimal _rate;

        public FixedRateProvider(decimal rate) => _rate = rate;

        public Task<decimal> GetRateAsync(string zone, ServiceLevel serviceLevel, bool isLetter, CancellationToken cancellationToken = default)
            => Task.FromResult(_rate);
    }

    private sealed class InMemoryIdentityVerificationRepository : IIdentityVerificationRepository
    {
        public List<IdentityVerification> Items { get; } = new();

        public Task AddAsync(IdentityVerification verification, CancellationToken cancellationToken = default)
        {
            Items.Add(verification);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyCollection<IdentityVerification>> GetByTransactionAsync(Guid transactionId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<IdentityVerification>>(Items.Where(v => v.TransactionId == transactionId).ToList());
    }

    private sealed class InMemoryBranchRepository : IBranchRepository
    {
        private readonly List<Branch> _items = new();

        public InMemoryBranchRepository(params Branch[] branches) => _items.AddRange(branches);

        public Task<IReadOnlyCollection<Branch>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<Branch>>(_items.ToList());

        public Task<Branch?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(b => b.Id == id));

        public Task<Branch?> GetByCodeAsync(BranchCode code, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(b => b.Code == code));

        public Task AddAsync(Branch entity, CancellationToken cancellationToken = default)
        {
            _items.Add(entity);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Branch entity, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryStaffRepository : IStaffRepository
    {
        private readonly List<Staff> _items = new();

        public InMemoryStaffRepository(params Staff[] staff) => _items.AddRange(staff);

        public Task<IReadOnlyCollection<Staff>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<Staff>>(_items.ToList());

        public Task<Staff?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(s => s.Id == id));

        public Task<Staff?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(s => s.Email == email));

        public Task AddAsync(Staff entity, CancellationToken cancellationToken = default)
        {
            _items.Add(entity);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Staff entity, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
