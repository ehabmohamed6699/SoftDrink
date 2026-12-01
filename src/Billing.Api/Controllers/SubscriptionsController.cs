using Billing.Api.Extensions;
using Billing.Application.Result;
using Billing.Application.Subscriptions;
using Billing.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Billing.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SubscriptionsController : ControllerBase
{
    private readonly ICreateSubscriptionHandler _handler;
    private readonly IChangePlanHandler _changePlanHandler;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSubscriptionRequest request, CancellationToken ct)
    {
        var result = await _handler.HandleAsync(new CreateSubscriptionCommand(request.PlanId, request.BillingCycle), ct);
        return result.ToActionResult();
    }

    public SubscriptionsController(ICreateSubscriptionHandler handler, IChangePlanHandler changePlanHandler)
    {
        _handler = handler;
        _changePlanHandler = changePlanHandler;
    }

    [HttpPost("{id:guid}/change-plan")]
    public async Task<IActionResult> ChangePlan(Guid id, [FromBody] ChangePlanRequest request, CancellationToken ct)
    {
        var result = await _changePlanHandler.HandleAsync(new ChangePlanCommand(id, request.NewPlanId, request.NewBillingCycle), ct);
        return result.ToActionResult();
    }
}

public record CreateSubscriptionRequest(Guid PlanId, BillingCycle BillingCycle);
public record ChangePlanRequest(Guid NewPlanId, BillingCycle? NewBillingCycle = null);