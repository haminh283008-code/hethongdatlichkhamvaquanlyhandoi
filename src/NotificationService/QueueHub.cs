using Microsoft.AspNetCore.SignalR;

namespace ClinicQueue.Notification;

public class QueueHub : Hub
{
    public static string DoctorGroup(int doctorId) => $"doctor-{doctorId}";
    public static string AppointmentGroup(int appointmentId) => $"appointment-{appointmentId}";

    public Task JoinDoctor(int doctorId) => Groups.AddToGroupAsync(Context.ConnectionId, DoctorGroup(doctorId));
    public Task LeaveDoctor(int doctorId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, DoctorGroup(doctorId));
    public Task JoinAppointment(int appointmentId) => Groups.AddToGroupAsync(Context.ConnectionId, AppointmentGroup(appointmentId));
}