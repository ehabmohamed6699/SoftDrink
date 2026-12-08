using Billing.Application.Abstractions.Repositories;
using Billing.Domain.Entities;
using Billing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Billing.Infrastructure.Repositories;

public class PaymentEventRepository : IPaymentEventRepository
{
    private readonly BillingDbContext _db;
    public PaymentEventRepository(BillingDbContext db) => _db = db;

    public async Task<PaymentEvent?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.PaymentEvents.FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<PaymentEvent?> GetByProviderEventIdAsync(string providerEventId, CancellationToken ct = default)
        => await _db.PaymentEvents.FirstOrDefaultAsync(e => e.ProviderEventId == providerEventId, ct);

    public async Task AddAsync(PaymentEvent e, CancellationToken ct = default)
        => await _db.PaymentEvents.AddAsync(e, ct);

    public void Update(PaymentEvent e) => _db.PaymentEvents.Update(e);

    public void Remove(PaymentEvent e) => _db.PaymentEvents.Remove(e);
}