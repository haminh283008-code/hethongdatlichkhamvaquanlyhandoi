namespace ClinicQueue.Shared.Entities;

public enum AppointmentStatus
{
    Pending,
    Confirmed,
    Serving,
    Completed,
    Cancelled
}

public class Doctor
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Specialty { get; set; } = "";
    public string Room { get; set; } = "";
    public List<Slot> Slots { get; set; } = new();
}

public class Slot
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsBooked { get; set; }
}

public class Appointment
{
    public int Id { get; set; }
    public string PatientName { get; set; } = "";
    public string PatientPhone { get; set; } = "";
    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }
    public int SlotId { get; set; }
    public Slot? Slot { get; set; }
    public DateOnly Date { get; set; }
    public int? TicketNumber { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class QueueState
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public DateOnly Date { get; set; }
    public int LastIssuedNumber { get; set; }
    public int CurrentServingNumber { get; set; }
}