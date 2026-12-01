using Billing.Application.Abstractions.Repositories;
using Billing.Domain.Entities;
using Billing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Billing.Infrastructure.Repositories;

public class InvoiceRepository : IInvoiceRepository
{
    private readonly BillingDbContext _db;
    public InvoiceRepository(BillingDbContext db) => _db = db;

    public async Task<Invoice?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.Invoices.FirstOrDefaultAsync(i => i.Id == id, ct);

    public async Task AddAsync(Invoice e, CancellationToken ct = default)
    {
        await _db.Invoices.AddAsync(e, ct);
    }

    public void Update(Invoice e) => _db.Invoices.Update(e);

    public void Remove(Invoice e) => _db.Invoices.Remove(e);

    public async Task<IReadOnlyList<Invoice>> GetBySubscriptionAsync(Guid subscriptionId, CancellationToken ct = default)
        => await _db.Invoices.Where(i => i.SubscriptionId == subscriptionId).ToListAsync(ct);
}