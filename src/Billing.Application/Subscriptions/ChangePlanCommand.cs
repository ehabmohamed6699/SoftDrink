using Billing.Application.Result;
using Billing.Domain.Entities;
using Billing.Domain.Enums;

namespace Billing.Application.Subscriptions;

public record ChangePlanCommand(Guid SubscriptionId, Guid NewPlanId, BillingCycle? NewBillingCycle = null);

public record ChangePlanResult(Guid SubscriptionId, Guid InvoiceId, decimal Amount);

public interface IChangePlanHandler
{
    Task<Result<ChangePlanResult>> HandleAsync(ChangePlanCommand command, CancellationToken ct = default);
}