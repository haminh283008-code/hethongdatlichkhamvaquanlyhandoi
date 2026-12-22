using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ClinicQueue.Shared.Messaging;

public abstract class RabbitConsumerService<T> : BackgroundService
{
    private readonly RabbitMqConnection _connection;
    protected ILogger Log { get; }

    protected RabbitConsumerService(RabbitMqConnection connection, ILogger logger)
    {
        _connection = connection;
        Log = logger;
    }

    protected abstract string QueueName { get; }
    protected abstract Task HandleAsync(T message, CancellationToken ct);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();

        var channel = _connection.CreateChannel();
        channel.BasicQos(0, 1, false);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.Received += async (_, ea) =>
        {
            try
            {
                var message = JsonSerializer.Deserialize<T>(ea.Body.Span, Json.Options)
                              ?? throw new InvalidOperationException("Message rỗng");
                await HandleAsync(message, stoppingToken);
                channel.BasicAck(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                Log.LogError(ex, "Xử lý message từ {Queue} thất bại (redelivered={Redelivered})", QueueName, ea.Redelivered);
                channel.BasicNack(ea.DeliveryTag, false, requeue: !ea.Redelivered);
            }
        };

        channel.BasicConsume(QueueName, autoAck: false, consumer);
        Log.LogInformation("Đang lắng nghe queue {Queue}", QueueName);

        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        catch (OperationCanceledException) { }

        channel.Close();
    }
}