using Billing.Application.Abstractions;
using Billing.Application.Abstractions.Repositories;
using Billing.Application.Result;
using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Proration;
using Microsoft.EntityFrameworkCore;

namespace Billing.Application.Subscriptions;

public class ChangePlanHandler : IChangePlanHandler
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly IPlanRepository _plans;
    private readonly IInvoiceRepository _invoices;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IResultBuilder _resultBuilder;

    public ChangePlanHandler(
        ISubscriptionRepository subscriptions,
        IPlanRepository plans,
        IInvoiceRepository invoices,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork,
        IResultBuilder resultBuilder)
    {
        _subscriptions = subscriptions;
        _plans = plans;
        _invoices = invoices;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
        _resultBuilder = resultBuilder;
    }

    public async Task<Result<ChangePlanResult>> HandleAsync(ChangePlanCommand command, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;

        var subscription = await _subscriptions.GetByIdAsync(command.SubscriptionId, ct);
        if (subscription is null || subscription.TenantId != tenantId)
            return _resultBuilder.NotFound<ChangePlanResult>("Subscription not found.");

        var newPlan = await _plans.GetByIdAsync(command.NewPlanId, ct);
        if (newPlan is null)
            return _resultBuilder.NotFound<ChangePlanResult>("Plan not found.");

        var oldPlan = await _plans.GetByIdAsync(subscription.PlanId, ct);
        if (oldPlan is null)
            return _resultBuilder.NotFound<ChangePlanResult>("Current plan not found.");

        var cycle = command.NewBillingCycle ?? subscription.BillingCycle;

        var amount = ProrationCalculator.Compute(
            oldPlan, newPlan, subscription.BillingCycle, cycle,
            subscription.CurrentPeriodStart, subscription.CurrentPeriodEnd, DateTime.UtcNow);

        subscription.PlanId = newPlan.Id;
        subscription.BillingCycle = cycle;

        var invoice = new Invoice
        {
            TenantId = tenantId,
            SubscriptionId = subscription.Id,
            Amount = amount,
            Status = InvoiceStatus.Issued,
            PeriodStart = subscription.CurrentPeriodStart,
            PeriodEnd = subscription.CurrentPeriodEnd,
            IssuedAt = DateTime.UtcNow,
            ProrationDetails = $"Change from {oldPlan.Name} to {newPlan.Name}"
        };

        _subscriptions.Update(subscription);
        await _invoices.AddAsync(invoice, ct);
        try
        {
            await _unitOfWork.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return _resultBuilder.Conflict<ChangePlanResult>("Subscription was modified concurrently.");
        }

        return _resultBuilder.Success(new ChangePlanResult(subscription.Id, invoice.Id, amount));
    }
}