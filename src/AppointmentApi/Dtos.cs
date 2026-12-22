namespace ClinicQueue.Api;

public record DoctorDto(int Id, string Name, string Specialty, string Room);

public record SlotDto(int Id, DateOnly Date, TimeOnly StartTime, TimeOnly EndTime, bool IsBooked);

public record CreateAppointmentRequest(string PatientName, string PatientPhone, int DoctorId, int SlotId);

public record AppointmentDto(
    int Id, string PatientName, string PatientPhone,
    int DoctorId, string DoctorName, string Room,
    DateOnly Date, TimeOnly StartTime, TimeOnly EndTime,
    int? TicketNumber, string Status,
    int CurrentServing, int? PeopleAhead);

public record QueueDto(int DoctorId, string DoctorName, DateOnly Date, int CurrentServing, int LastIssued, int Waiting);