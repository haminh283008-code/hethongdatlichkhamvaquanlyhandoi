using ClinicQueue.Shared.Data;
using Microsoft.EntityFrameworkCore;

namespace ClinicQueue.Api.Endpoints;

public static class DoctorEndpoints
{
    public static IEndpointRouteBuilder MapDoctorEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/doctors", async (string? q, string? specialty, AppDbContext db, CancellationToken ct) =>
        {
            var query = db.Doctors.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(d => EF.Functions.ILike(d.Name, $"%{q}%"));
            if (!string.IsNullOrWhiteSpace(specialty))
                query = query.Where(d => EF.Functions.ILike(d.Specialty, $"%{specialty}%"));

            var doctors = await query
                .OrderBy(d => d.Name)
                .Select(d => new DoctorDto(d.Id, d.Name, d.Specialty, d.Room))
                .ToListAsync(ct);
            return Results.Ok(doctors);
        });

        app.MapGet("/doctors/{id:int}/slots", async (int id, DateOnly? date, bool? onlyAvailable, AppDbContext db, CancellationToken ct) =>
        {
            if (!await db.Doctors.AnyAsync(d => d.Id == id, ct))
                return Results.NotFound(new { error = "Không tìm thấy bác sĩ." });

            var day = date ?? DateOnly.FromDateTime(DateTime.Now);
            var query = db.Slots.AsNoTracking().Where(s => s.DoctorId == id && s.Date == day);
            if (onlyAvailable ?? true)
                query = query.Where(s => !s.IsBooked);

            var slots = await query
                .OrderBy(s => s.StartTime)
                .Select(s => new SlotDto(s.Id, s.Date, s.StartTime, s.EndTime, s.IsBooked))
                .ToListAsync(ct);
            return Results.Ok(slots);
        });

        return app;
    }
}