using ClinicQueue.Shared.Data;
using ClinicQueue.Shared.Entities;
using ClinicQueue.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ClinicQueue.Api.Endpoints;

public static class AppointmentEndpoints
{
    public static IEndpointRouteBuilder MapAppointmentEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/appointments");
        g.MapPost("", Create);
        g.MapGet("/{id:int}", Get);
        g.MapGet("", ListByPhone);
        g.MapDelete("/{id:int}", Cancel);
        return app;
    }

    private static async Task<IResult> Create(
        CreateAppointmentRequest req,
        AppDbContext db,
        MessagePublisher bus,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.PatientName) || string.IsNullOrWhiteSpace(req.PatientPhone))
            return Results.BadRequest(new { error = "patientName và patientPhone là bắt buộc." });

        var slot = await db.Slots.AsNoTracking().FirstOrDefaultAsync(s => s.Id == req.SlotId, ct);
        if (slot is null || slot.DoctorId != req.DoctorId)
            return Results.NotFound(new { error = "Không tìm thấy khung giờ của bác sĩ này." });
        if (slot.Date < DateOnly.FromDateTime(DateTime.Now))
            return Results.BadRequest(new { error = "Khung giờ đã qua." });

        var reserved = await db.Slots
            .Where(s => s.Id == slot.Id && !s.IsBooked)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsBooked, true), ct);
        if (reserved == 0)
            return Results.Conflict(new { error = "Khung giờ đã có người đặt." });

        var appointment = new Appointment
        {
            PatientName = req.PatientName.Trim(),
            PatientPhone = req.PatientPhone.Trim(),
            DoctorId = slot.DoctorId,
            SlotId = slot.Id,
            Date = slot.Date,
            Status = AppointmentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync(ct);

        bus.Publish("", Topology.TicketRequestQueue, new TicketRequestedMessage(appointment.Id));

        return Results.Accepted($"/appointments/{appointment.Id}", new
        {
            appointment.Id,
            Status = appointment.Status.ToString(),
            Message = "Đã nhận yêu cầu, số thứ tự đang được xử lý."
        });
    }

    private static async Task<IResult> Get(int id, AppDbContext db, CancellationToken ct)
    {
        var a = await db.Appointments.AsNoTracking()
            .Include(x => x.Doctor).Include(x => x.Slot)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        return a is null
            ? Results.NotFound(new { error = "Không tìm thấy lịch hẹn." })
            : Results.Ok(await ToDto(db, a, ct));
    }

    private static async Task<IResult> ListByPhone(string phone, AppDbContext db, CancellationToken ct)
    {
        var items = await db.Appointments.AsNoTracking()
            .Include(x => x.Doctor).Include(x => x.Slot)
            .Where(x => x.PatientPhone == phone)
            .OrderByDescending(x => x.CreatedAt)
            .Take(20)
            .ToListAsync(ct);

        var result = new List<AppointmentDto>();
        foreach (var a in items) result.Add(await ToDto(db, a, ct));
        return Results.Ok(result);
    }

    private static async Task<IResult> Cancel(
        int id,
        AppDbContext db,
        MessagePublisher bus,
        CancellationToken ct)
    {
        var a = await db.Appointments.Include(x => x.Slot).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (a is null) return Results.NotFound(new { error = "Không tìm thấy lịch hẹn." });
        if (a.Status == AppointmentStatus.Cancelled) return Results.NoContent();
        if (a.Status is AppointmentStatus.Serving or AppointmentStatus.Completed)
            return Results.Conflict(new { error = "Lịch hẹn đang/đã được khám, không thể hủy." });

        a.Status = AppointmentStatus.Cancelled;
        a.UpdatedAt = DateTime.UtcNow;
        if (a.Slot is not null) a.Slot.IsBooked = false;
        await db.SaveChangesAsync(ct);

        var qs = await db.QueueStates.AsNoTracking().FirstOrDefaultAsync(q => q.DoctorId == a.DoctorId && q.Date == a.Date, ct);
        bus.Publish(Topology.EventsExchange, Topology.AppointmentCancelledKey, new QueueEvent(EventTypes.AppointmentCancelled, a.DoctorId, a.Date, a.Id, a.TicketNumber, qs?.CurrentServingNumber ?? 0, qs?.LastIssuedNumber ?? 0, DateTime.UtcNow));

        return Results.NoContent();
    }

    internal static async Task<AppointmentDto> ToDto(AppDbContext db, Appointment a, CancellationToken ct)
    {
        var current = await db.QueueStates
            .Where(q => q.DoctorId == a.DoctorId && q.Date == a.Date)
            .Select(q => q.CurrentServingNumber)
            .FirstOrDefaultAsync(ct);

        int? ahead = null;
        if (a.Status == AppointmentStatus.Confirmed && a.TicketNumber is int ticket)
        {
            ahead = await db.Appointments.CountAsync(x =>
                x.DoctorId == a.DoctorId && x.Date == a.Date &&
                x.Status == AppointmentStatus.Confirmed && x.TicketNumber < ticket, ct);
        }

        return new AppointmentDto(
            a.Id, a.PatientName, a.PatientPhone,
            a.DoctorId, a.Doctor?.Name ?? "", a.Doctor?.Room ?? "",
            a.Date, a.Slot?.StartTime ?? default, a.Slot?.EndTime ?? default,
            a.TicketNumber, a.Status.ToString(), current, ahead);
    }
}