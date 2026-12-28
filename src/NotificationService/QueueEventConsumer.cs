using ClinicQueue.Shared.Messaging;
using Microsoft.AspNetCore.SignalR;

namespace ClinicQueue.Notification;

public sealed class QueueEventConsumer : RabbitConsumerService<QueueEvent>
{
    private readonly IHubContext<QueueHub> _hub;

    public QueueEventConsumer(
        RabbitMqConnection connection,
        IHubContext<QueueHub> hub,
        ILogger<QueueEventConsumer> logger) : base(connection, logger)
    {
        _hub = hub;
    }

    protected override string QueueName => Topology.NotificationQueue;

    protected override async Task HandleAsync(QueueEvent e, CancellationToken ct)
    {
        await _hub.Clients.Group(QueueHub.DoctorGroup(e.DoctorId)).SendAsync(e.Type, e, ct);

        if (e.AppointmentId is int appointmentId)
            await _hub.Clients.Group(QueueHub.AppointmentGroup(appointmentId)).SendAsync(e.Type, e, ct);

        Log.LogInformation("Đã đẩy {Type} (bác sĩ {Doctor})", e.Type, e.DoctorId);
    }
}