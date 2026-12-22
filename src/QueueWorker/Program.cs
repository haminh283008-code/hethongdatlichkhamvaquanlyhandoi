using ClinicQueue.Shared.Data;
using ClinicQueue.Shared.Messaging;
using ClinicQueue.Worker;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddRabbitMq(builder.Configuration);

builder.Services.AddHostedService<TicketRequestConsumer>();
builder.Services.AddHostedService<AdvanceQueueConsumer>();

await builder.Build().RunAsync();