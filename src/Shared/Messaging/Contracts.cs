using System.Text.Json;

namespace ClinicQueue.Shared.Messaging;

public record TicketRequestedMessage(int AppointmentId);

public record AdvanceQueueMessage(int DoctorId, DateOnly Date);

public record QueueEvent(
    string Type,
    int DoctorId,
    DateOnly Date,
    int? AppointmentId,
    int? TicketNumber,
    int CurrentServing,
    int LastIssued,
    DateTime At);

public static class EventTypes
{
    public const string TicketIssued = "TicketIssued";
    public const string QueueUpdated = "QueueUpdated";
    public const string AppointmentCancelled = "AppointmentCancelled";
}

public static class Json
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}