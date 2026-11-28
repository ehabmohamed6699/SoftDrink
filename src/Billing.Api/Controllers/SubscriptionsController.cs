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
    public SubscriptionsController(ICreateSubscriptionHandler handler) => _handler = handler;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSubscriptionRequest request, CancellationToken ct)
    {
        var result = await _handler.HandleAsync(new CreateSubscriptionCommand(request.PlanId, request.BillingCycle), ct);
        return result.ToActionResult();
    }
}

public record CreateSubscriptionRequest(Guid PlanId, BillingCycle BillingCycle);