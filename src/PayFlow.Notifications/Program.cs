using MassTransit;
using Microsoft.EntityFrameworkCore;
using PayFlow.Notifications.Consumers;
using PayFlow.Notifications.Persistence;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<NotificationsDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Notifications")));

builder.Services.AddMassTransit(x =>
{
    // Inbox for consumers: messages are deduplicated and processed inside one DB transaction.
    x.AddEntityFrameworkOutbox<NotificationsDbContext>(o => o.UsePostgres());

    x.AddConsumer<PaymentInitiatedConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbit = builder.Configuration.GetSection("RabbitMq");
        cfg.Host(rabbit["Host"]!, "/", h =>
        {
            h.Username(rabbit["Username"]!);
            h.Password(rabbit["Password"]!);
        });

        // 1s, 5s, 15s between attempts; must be set before ConfigureEndpoints
        cfg.UseMessageRetry(r => r.Intervals(1000, 5000, 15000));

        cfg.ConfigureEndpoints(context);
    });
});

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<NotificationsDbContext>().Database.Migrate();
}

host.Run();