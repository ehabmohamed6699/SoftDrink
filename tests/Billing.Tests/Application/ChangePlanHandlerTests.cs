using Billing.Application.Abstractions;
using Billing.Application.Abstractions.Repositories;
using Billing.Application.Result;
using Billing.Application.Subscriptions;
using Billing.Domain.Entities;
using Billing.Domain.Enums;

namespace Billing.Tests.Application;

public class ChangePlanHandlerTests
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

    private class InMemoryInvoiceRepo : IInvoiceRepository
    {
        public List<Invoice> Invoices = new();
        public Task<Invoice?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Invoices.FirstOrDefault(i => i.Id == id));
        public Task AddAsync(Invoice e, CancellationToken ct = default) { Invoices.Add(e); return Task.CompletedTask; }
        public void Update(Invoice e) { }
        public void Remove(Invoice e) { Invoices.Remove(e); }
        public Task<IReadOnlyList<Invoice>> GetBySubscriptionAsync(Guid subscriptionId, CancellationToken ct = default)
            => Task.FromResult((IReadOnlyList<Invoice>)Invoices.Where(i => i.SubscriptionId == subscriptionId).ToList());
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
    public async Task Change_ValidPlan_UpdatesAndCreatesInvoice()
    {
        var planRepo = new InMemoryPlanRepo();
        var oldPlan = new Plan { Name = "Starter", MonthlyPrice = 10, AnnualPrice = 100 };
        var newPlan = new Plan { Name = "Pro", MonthlyPrice = 20, AnnualPrice = 200 };
        planRepo.Plans.AddRange(new[] { oldPlan, newPlan });

        var subRepo = new InMemorySubRepo();
        var tenantId = Guid.NewGuid();
        var sub = new Subscription { TenantId = tenantId, PlanId = oldPlan.Id, BillingCycle = BillingCycle.Monthly, CurrentPeriodStart = DateTime.UtcNow.AddDays(-15), CurrentPeriodEnd = DateTime.UtcNow.AddDays(15) };
        subRepo.Subs.Add(sub);

        var invoiceRepo = new InMemoryInvoiceRepo();
        var tenant = new FakeTenantContext { TenantId = tenantId };
        var handler = new ChangePlanHandler(subRepo, planRepo, invoiceRepo, tenant, new FakeUow(), new ResultBuilder());

        var result = await handler.HandleAsync(new ChangePlanCommand(sub.Id, newPlan.Id));

        Assert.True(result.IsSuccess);
        Assert.Equal(newPlan.Id, subRepo.Subs[0].PlanId);
        Assert.Single(invoiceRepo.Invoices);
    }

    [Fact]
    public async Task Change_UnknownSubscription_ReturnsNotFound()
    {
        var planRepo = new InMemoryPlanRepo();
        var subRepo = new InMemorySubRepo();
        var invoiceRepo = new InMemoryInvoiceRepo();
        var tenant = new FakeTenantContext { TenantId = Guid.NewGuid() };
        var handler = new ChangePlanHandler(subRepo, planRepo, invoiceRepo, tenant, new FakeUow(), new ResultBuilder());

        var result = await handler.HandleAsync(new ChangePlanCommand(Guid.NewGuid(), Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task Change_CrossTenant_ReturnsNotFound()
    {
        var planRepo = new InMemoryPlanRepo();
        var plan = new Plan { Name = "Starter", MonthlyPrice = 10, AnnualPrice = 100 };
        planRepo.Plans.Add(plan);
        var subRepo = new InMemorySubRepo();
        var sub = new Subscription { TenantId = Guid.NewGuid(), PlanId = plan.Id };
        subRepo.Subs.Add(sub);

        var invoiceRepo = new InMemoryInvoiceRepo();
        var tenant = new FakeTenantContext { TenantId = Guid.NewGuid() };
        var handler = new ChangePlanHandler(subRepo, planRepo, invoiceRepo, tenant, new FakeUow(), new ResultBuilder());

        var result = await handler.HandleAsync(new ChangePlanCommand(sub.Id, plan.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultErrorType.NotFound, result.Error!.Type);
    }
}