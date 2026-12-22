using ClinicQueue.Shared.Data;
using ClinicQueue.Shared.Entities;
using ClinicQueue.Shared.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace ClinicQueue.Worker;

public sealed class TicketRequestConsumer : RabbitConsumerService<TicketRequestedMessage>
{
    private const string NextNumberSql = @"
        INSERT INTO ""QueueStates"" (""DoctorId"", ""Date"", ""LastIssuedNumber"", ""CurrentServingNumber"")
        VALUES (@doctorId, @date, 1, 0)
        ON CONFLICT (""DoctorId"", ""Date"")
        DO UPDATE SET ""LastIssuedNumber"" = ""QueueStates"".""LastIssuedNumber"" + 1
        RETURNING ""LastIssuedNumber""";

    private readonly IServiceScopeFactory _scopes;
    private readonly MessagePublisher _bus;

    public TicketRequestConsumer(
        RabbitMqConnection connection,
        IServiceScopeFactory scopes,
        MessagePublisher bus,
        ILogger<TicketRequestConsumer> logger) : base(connection, logger)
    {
        _scopes = scopes;
        _bus = bus;
    }

    protected override string QueueName => Topology.TicketRequestQueue;

    protected override async Task HandleAsync(TicketRequestedMessage message, CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == message.AppointmentId, ct);
        if (appointment is null)
        {
            Log.LogWarning("Không tìm thấy lịch hẹn {Id}, bỏ qua", message.AppointmentId);
            return;
        }
        if (appointment.Status != AppointmentStatus.Pending)
        {
            Log.LogInformation("Lịch hẹn {Id} ở trạng thái {Status}, bỏ qua", appointment.Id, appointment.Status);
            return;
        }

        int number;
        await using (var cmd = db.Database.GetDbConnection().CreateCommand())
        {
            cmd.Transaction = tx.GetDbTransaction();
            cmd.CommandText = NextNumberSql;
            cmd.Parameters.Add(new NpgsqlParameter("doctorId", appointment.DoctorId));
            cmd.Parameters.Add(new NpgsqlParameter("date", appointment.Date));
            number = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
        }

        appointment.TicketNumber = number;
        appointment.Status = AppointmentStatus.Confirmed;
        appointment.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        var current = await db.QueueStates.AsNoTracking()
            .Where(q => q.DoctorId == appointment.DoctorId && q.Date == appointment.Date)
            .Select(q => q.CurrentServingNumber)
            .FirstAsync(ct);

        await tx.CommitAsync(ct);

        _bus.Publish(Topology.EventsExchange, Topology.TicketIssuedKey,
            new QueueEvent(EventTypes.TicketIssued, appointment.DoctorId, appointment.Date,
                appointment.Id, number, current, number, DateTime.UtcNow));

        Log.LogInformation("Đã cấp số {Number} cho lịch hẹn {Id}", number, appointment.Id);
    }
}