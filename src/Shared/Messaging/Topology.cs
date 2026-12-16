using RabbitMQ.Client;

namespace ClinicQueue.Shared.Messaging;

public static class Topology
{
    public const string EventsExchange = "clinic.events";
    public const string TicketRequestQueue = "ticket.requests";
    public const string AdvanceQueue = "queue.advance";
    public const string NotificationQueue = "notification.events";

    public const string TicketIssuedKey = "ticket.issued";
    public const string QueueUpdatedKey = "queue.updated";
    public const string AppointmentCancelledKey = "appointment.cancelled";

    public static void Declare(IModel ch)
    {
        ch.ExchangeDeclare(EventsExchange, ExchangeType.Topic, durable: true);

        ch.QueueDeclare(TicketRequestQueue, durable: true, exclusive: false, autoDelete: false);
        ch.QueueDeclare(AdvanceQueue, durable: true, exclusive: false, autoDelete: false);

        ch.QueueDeclare(NotificationQueue, durable: true, exclusive: false, autoDelete: false);
        ch.QueueBind(NotificationQueue, EventsExchange, "#");
    }
}