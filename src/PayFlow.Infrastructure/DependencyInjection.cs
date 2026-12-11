using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PayFlow.Application.Gateways;
using PayFlow.Application.Idempotency;
using PayFlow.Application.Payments;
using PayFlow.Infrastructure.Gateways.FakeBank;
using PayFlow.Infrastructure.Persistence;

namespace PayFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services,string connectionString)
    {
        services.AddDbContext<PayFlowDbContext>(o => o.UseNpgsql(connectionString));
        services.AddScoped<IPaymentStore, EfPaymentStore>();
        services.AddScoped<IIdempotencyStore, EfIdempotencyStore>();
        services.AddSingleton<IPaymentGateway, FakeBankGateway>();

        return services;
    }
}
