namespace ClinicQueue.Api;

public record DoctorDto(int Id, string Name, string Specialty, string Room);

public record SlotDto(int Id, DateOnly Date, TimeOnly StartTime, TimeOnly EndTime, bool IsBooked);