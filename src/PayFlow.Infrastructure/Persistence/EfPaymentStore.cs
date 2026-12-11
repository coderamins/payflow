using Microsoft.EntityFrameworkCore;
using PayFlow.Application.Payments;
using PayFlow.Domain;

namespace PayFlow.Infrastructure.Persistence;

public sealed class EfPaymentStore(PayFlowDbContext db) : IPaymentStore
{
    public async Task AddAsync(Payment payment, CancellationToken ct) => await db.Payments.AddAsync(payment, ct);

    public Task<Payment?> FindAsync(long id, CancellationToken ct) =>
        db.Payments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}