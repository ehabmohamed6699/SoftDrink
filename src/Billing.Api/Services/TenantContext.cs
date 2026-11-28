using Billing.Application.Abstractions;

namespace Billing.Api.Services;

public class TenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _accessor;
    public TenantContext(IHttpContextAccessor accessor) => _accessor = accessor;
    public Guid TenantId
    {
        get
        {
            var header = _accessor.HttpContext?.Request.Headers["X-Tenant-Id"].FirstOrDefault();
            return Guid.TryParse(header, out var id) ? id : Guid.Empty;
        }
    }
}