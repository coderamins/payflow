using PayFlow.Domain;

namespace PayFlow.Application.Payments;

public interface IPaymentStore
{
    Task AddAsync(Payment payment, CancellationToken cancellationToken = default);
    Task<Payment?> FindAsync(long Id, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken ct);

}
