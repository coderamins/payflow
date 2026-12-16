using Microsoft.EntityFrameworkCore;
using PayFlow.Application.Payments;
using PayFlow.Domain;

namespace PayFlow.Infrastructure.Persistence;

public sealed class EfPaymentStore(PayFlowDbContext db) : IPaymentStore
{
    public async Task AddAsync(Payment payment, CancellationToken ct) => await db.Payments.AddAsync(payment, ct);

    public Task<Payment?> FindAsync(long id, CancellationToken ct) =>
        db.Payments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<Payment?> FindForUpdateAsync(long id, CancellationToken ct) =>
        db.Payments.SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException(ex);
        }
    }
}