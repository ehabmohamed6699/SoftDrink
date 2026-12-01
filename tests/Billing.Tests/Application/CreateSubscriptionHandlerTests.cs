using Billing.Application.Abstractions;
using Billing.Application.Abstractions.Repositories;
using Billing.Application.Result;
using Billing.Application.Subscriptions;
using Billing.Domain.Entities;
using Billing.Domain.Enums;

namespace Billing.Tests.Application;

public class CreateSubscriptionHandlerTests
{
    private class InMemoryPlanRepo : IPlanRepository
    {
        public List<Plan> Plans = new();
        public Task<Plan?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Plans.FirstOrDefault(p => p.Id == id));
        public Task<Plan?> GetByNameAsync(string name, CancellationToken ct = default) => Task.FromResult(Plans.FirstOrDefault(p => p.Name == name));
        public Task AddAsync(Plan e, CancellationToken ct = default) { Plans.Add(e); return Task.CompletedTask; }
        public void Update(Plan e) { }
        public void Remove(Plan e) { Plans.Remove(e); }
    }

    private class InMemorySubRepo : ISubscriptionRepository
    {
        public List<Subscription> Subs = new();
        public Task<Subscription?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Subs.FirstOrDefault(s => s.Id == id));
        public Task<Subscription?> GetByTenantAsync(Guid tenantId, CancellationToken ct = default) => Task.FromResult(Subs.FirstOrDefault(s => s.TenantId == tenantId));
        public Task AddAsync(Subscription e, CancellationToken ct = default) { Subs.Add(e); return Task.CompletedTask; }
        public void Update(Subscription e) { }
        public void Remove(Subscription e) { Subs.Remove(e); }
    }

    private class FakeUow : IUnitOfWork
    {
        public Task<int> CommitAsync(CancellationToken ct = default) => Task.FromResult(1);
    }

    private class FakeTenantContext : ITenantContext
    {
        public Guid TenantId { get; set; }
    }

    [Fact]
    public async Task Create_ValidPlan_StartsTrial()
    {
        var planRepo = new InMemoryPlanRepo();
        var plan = new Plan { Name = "Starter", MonthlyPrice = 10, AnnualPrice = 100 };
        planRepo.Plans.Add(plan);
        var subRepo = new InMemorySubRepo();
        var tenant = new FakeTenantContext { TenantId = Guid.NewGuid() };
        var handler = new CreateSubscriptionHandler(subRepo, planRepo, tenant, new FakeUow(), new ResultBuilder());

        var before = DateTime.UtcNow;
        var result = await handler.HandleAsync(new CreateSubscriptionCommand(plan.Id, BillingCycle.Monthly));

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("Trial", result.Value!.Status);
        Assert.True(result.Value.TrialEndsAt >= before.AddDays(29));
    }

    [Fact]
    public async Task Create_UnknownPlan_ReturnsNotFound()
    {
        var planRepo = new InMemoryPlanRepo();
        var subRepo = new InMemorySubRepo();
        var tenant = new FakeTenantContext { TenantId = Guid.NewGuid() };
        var handler = new CreateSubscriptionHandler(subRepo, planRepo, tenant, new FakeUow(), new ResultBuilder());

        var result = await handler.HandleAsync(new CreateSubscriptionCommand(Guid.NewGuid(), BillingCycle.Monthly));

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task Create_DuplicateSubscription_ReturnsConflict()
    {
        var planRepo = new InMemoryPlanRepo();
        var plan = new Plan { Name = "Starter", MonthlyPrice = 10, AnnualPrice = 100 };
        planRepo.Plans.Add(plan);
        var subRepo = new InMemorySubRepo();
        var tenantId = Guid.NewGuid();
        subRepo.Subs.Add(new Subscription { TenantId = tenantId, PlanId = plan.Id });
        var tenant = new FakeTenantContext { TenantId = tenantId };
        var handler = new CreateSubscriptionHandler(subRepo, planRepo, tenant, new FakeUow(), new ResultBuilder());

        var result = await handler.HandleAsync(new CreateSubscriptionCommand(plan.Id, BillingCycle.Monthly));

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultErrorType.Conflict, result.Error!.Type);
    }
}