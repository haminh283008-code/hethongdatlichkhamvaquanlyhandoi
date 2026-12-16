using System.Text.Json;
using RabbitMQ.Client;

namespace ClinicQueue.Shared.Messaging;

public sealed class MessagePublisher
{
    private readonly RabbitMqConnection _connection;

    public MessagePublisher(RabbitMqConnection connection) => _connection = connection;

    public void Publish<T>(string exchange, string routingKey, T message)
    {
        using var channel = _connection.CreateChannel();
        var props = channel.CreateBasicProperties();
        props.Persistent = true;
        props.ContentType = "application/json";

        var body = JsonSerializer.SerializeToUtf8Bytes(message, Json.Options);
        channel.BasicPublish(exchange, routingKey, props, body);
    }
}