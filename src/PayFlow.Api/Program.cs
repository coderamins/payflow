using MassTransit;
using Microsoft.EntityFrameworkCore;
using PayFlow.Api.Consumers;
using PayFlow.Api.Endpoints;
using PayFlow.Application.Payments;
using PayFlow.Infrastructure;
using PayFlow.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("PayFlow")!);
builder.Services.AddScoped<CreatePaymentHandler>();
builder.Services.AddScoped<PaymentLifecycleHandler>();
builder.Services.AddMassTransit(x =>
{
    x.AddEntityFrameworkOutbox<PayFlowDbContext>(o =>
    {
        o.UsePostgres();
        o.UseBusOutbox();
    });

    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbit = builder.Configuration.GetSection("RabbitMq");
        cfg.Host(rabbit["Host"]!, "/", h =>
        {
            h.Username(rabbit["Username"]!);
            h.Password(rabbit["Password"]!);
        });

        cfg.ConfigureEndpoints(context);
        cfg.UseMessageRetry(r => r.Intervals(500, 2000, 5000));
        cfg.ConfigureEndpoints(context);
    });

    x.AddConsumer<ExpirePaymentConsumer>();
    x.AddConsumer<ReversePaymentConsumer>();
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // Dev convenience only; in production, run migrations as a separate pipeline step.
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<PayFlowDbContext>().Database.Migrate();
}

app.MapPaymentEndpoints();
app.Run();