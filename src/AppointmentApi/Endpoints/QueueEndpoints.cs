using ClinicQueue.Shared.Data;
using ClinicQueue.Shared.Entities;
using ClinicQueue.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ClinicQueue.Api.Endpoints;

public static class QueueEndpoints
{
    public static IEndpointRouteBuilder MapQueueEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/queues/{doctorId:int}", async (int doctorId, DateOnly? date, AppDbContext db, CancellationToken ct) =>
        {
            var doctor = await db.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.Id == doctorId, ct);
            if (doctor is null) return Results.NotFound(new { error = "Không tìm thấy bác sĩ." });

            var day = date ?? DateOnly.FromDateTime(DateTime.Now);
            var state = await db.QueueStates.AsNoTracking()
                .FirstOrDefaultAsync(q => q.DoctorId == doctorId && q.Date == day, ct);
            var waiting = await db.Appointments.CountAsync(a =>
                a.DoctorId == doctorId && a.Date == day && a.Status == AppointmentStatus.Confirmed, ct);

            return Results.Ok(new QueueDto(doctorId, doctor.Name, day,
                state?.CurrentServingNumber ?? 0, state?.LastIssuedNumber ?? 0, waiting));
        });

        app.MapPost("/queues/{doctorId:int}/next", async (int doctorId, AppDbContext db, MessagePublisher bus, CancellationToken ct) =>
        {
            if (!await db.Doctors.AnyAsync(d => d.Id == doctorId, ct))
                return Results.NotFound(new { error = "Không tìm thấy bác sĩ." });

            var today = DateOnly.FromDateTime(DateTime.Now);
            bus.Publish("", Topology.AdvanceQueue, new AdvanceQueueMessage(doctorId, today));
            return Results.Accepted();
        });

        return app;
    }
}