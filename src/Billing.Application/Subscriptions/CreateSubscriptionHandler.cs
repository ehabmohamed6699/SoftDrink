using Billing.Application.Abstractions;
using Billing.Application.Abstractions.Repositories;
using Billing.Application.Result;
using Billing.Domain.Entities;
using Billing.Domain.Enums;

namespace Billing.Application.Subscriptions;

public class CreateSubscriptionHandler : ICreateSubscriptionHandler
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly IPlanRepository _plans;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IResultBuilder _resultBuilder;

    public CreateSubscriptionHandler(
        ISubscriptionRepository subscriptions,
        IPlanRepository plans,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork,
        IResultBuilder resultBuilder)
    {
        _subscriptions = subscriptions;
        _plans = plans;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
        _resultBuilder = resultBuilder;
    }

    public async Task<Result<SubscriptionDto>> HandleAsync(CreateSubscriptionCommand command, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;

        var plan = await _plans.GetByIdAsync(command.PlanId, ct);
        if (plan is null)
            return _resultBuilder.NotFound<SubscriptionDto>("Plan not found.");

        var existing = await _subscriptions.GetByTenantAsync(tenantId, ct);
        if (existing is not null)
            return _resultBuilder.Conflict<SubscriptionDto>("Tenant already has a subscription.");

        var now = DateTime.UtcNow;
        var subscription = new Subscription
        {
            TenantId = tenantId,
            PlanId = plan.Id,
            BillingCycle = command.BillingCycle,
            Status = SubscriptionStatus.Trial,
            CurrentPeriodStart = now,
            CurrentPeriodEnd = now.AddDays(30),
            TrialEndsAt = now.AddDays(30)
        };

        await _subscriptions.AddAsync(subscription, ct);
        await _unitOfWork.CommitAsync(ct);

        var dto = new SubscriptionDto(
            subscription.Id,
            subscription.TenantId,
            subscription.PlanId,
            subscription.Status.ToString(),
            subscription.BillingCycle.ToString(),
            subscription.CurrentPeriodStart,
            subscription.CurrentPeriodEnd,
            subscription.TrialEndsAt);

        return _resultBuilder.Success(dto);
    }
}