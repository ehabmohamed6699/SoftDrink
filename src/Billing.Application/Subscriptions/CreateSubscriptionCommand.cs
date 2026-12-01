using Billing.Application.Result;
using Billing.Domain.Enums;

namespace Billing.Application.Subscriptions;

public record CreateSubscriptionCommand(Guid PlanId, BillingCycle BillingCycle);

public record SubscriptionDto(
    Guid Id,
    Guid TenantId,
    Guid PlanId,
    string Status,
    string BillingCycle,
    DateTime CurrentPeriodStart,
    DateTime CurrentPeriodEnd,
    DateTime? TrialEndsAt);

public interface ICreateSubscriptionHandler
{
    Task<Result<SubscriptionDto>> HandleAsync(CreateSubscriptionCommand command, CancellationToken ct = default);
}