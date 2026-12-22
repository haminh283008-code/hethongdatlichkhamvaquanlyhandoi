using ClinicQueue.Shared.Data;
using ClinicQueue.Shared.Entities;
using ClinicQueue.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ClinicQueue.Worker;

public sealed class AdvanceQueueConsumer : RabbitConsumerService<AdvanceQueueMessage>
{
    private readonly IServiceScopeFactory _scopes;
    private readonly MessagePublisher _bus;

    public AdvanceQueueConsumer(
        RabbitMqConnection connection,
        IServiceScopeFactory scopes,
        MessagePublisher bus,
        ILogger<AdvanceQueueConsumer> logger) : base(connection, logger)
    {
        _scopes = scopes;
        _bus = bus;
    }

    protected override string QueueName => Topology.AdvanceQueue;

    protected override async Task HandleAsync(AdvanceQueueMessage message, CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var state = await db.QueueStates.FirstOrDefaultAsync(
            q => q.DoctorId == message.DoctorId && q.Date == message.Date, ct);
        if (state is null || state.CurrentServingNumber >= state.LastIssuedNumber)
        {
            Log.LogInformation("Bác sĩ {Doctor}: không còn số để gọi", message.DoctorId);
            return;
        }

        var appointments = db.Appointments.Where(a => a.DoctorId == message.DoctorId && a.Date == message.Date);

        if (state.CurrentServingNumber > 0)
        {
            var serving = await appointments.FirstOrDefaultAsync(
                a => a.TicketNumber == state.CurrentServingNumber && a.Status == AppointmentStatus.Serving, ct);
            if (serving is not null)
            {
                serving.Status = AppointmentStatus.Completed;
                serving.UpdatedAt = DateTime.UtcNow;
            }
        }

        int? nextAppointmentId = null;
        while (state.CurrentServingNumber < state.LastIssuedNumber)
        {
            state.CurrentServingNumber++;
            var next = await appointments.FirstOrDefaultAsync(a => a.TicketNumber == state.CurrentServingNumber, ct);
            if (next is null || next.Status == AppointmentStatus.Cancelled) continue;

            next.Status = AppointmentStatus.Serving;
            next.UpdatedAt = DateTime.UtcNow;
            nextAppointmentId = next.Id;
            break;
        }

        await db.SaveChangesAsync(ct);

        _bus.Publish(Topology.EventsExchange, Topology.QueueUpdatedKey,
            new QueueEvent(EventTypes.QueueUpdated, message.DoctorId, message.Date,
                nextAppointmentId, state.CurrentServingNumber, state.CurrentServingNumber,
                state.LastIssuedNumber, DateTime.UtcNow));

        Log.LogInformation("Bác sĩ {Doctor}: đang phục vụ số {Number}", message.DoctorId, state.CurrentServingNumber);
    }
}