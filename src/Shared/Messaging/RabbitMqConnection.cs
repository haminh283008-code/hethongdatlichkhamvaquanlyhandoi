using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace ClinicQueue.Shared.Messaging;

public class RabbitMqOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string User { get; set; } = "guest";
    public string Password { get; set; } = "guest";
}

public sealed class RabbitMqConnection : IDisposable
{
    private readonly ConnectionFactory _factory;
    private readonly ILogger<RabbitMqConnection> _log;
    private readonly object _lock = new();
    private IConnection? _connection;

    public RabbitMqConnection(IOptions<RabbitMqOptions> options, ILogger<RabbitMqConnection> log)
    {
        var o = options.Value;
        _log = log;
        _factory = new ConnectionFactory
        {
            HostName = o.Host,
            Port = o.Port,
            UserName = o.User,
            Password = o.Password,
            DispatchConsumersAsync = true,
            AutomaticRecoveryEnabled = true
        };
    }

    public IConnection Get()
    {
        lock (_lock)
        {
            if (_connection is { IsOpen: true }) return _connection;

            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    _connection = _factory.CreateConnection();
                    using var ch = _connection.CreateModel();
                    Topology.Declare(ch);
                    _log.LogInformation("Đã kết nối RabbitMQ");
                    return _connection;
                }
                catch (Exception ex) when (attempt < 30)
                {
                    _log.LogWarning("RabbitMQ chưa sẵn sàng ({Attempt}/30): {Message}", attempt, ex.Message);
                    Thread.Sleep(2000);
                }
            }
        }
    }

    public IModel CreateChannel() => Get().CreateModel();

    public void Dispose() => _connection?.Dispose();
}

public static class RabbitMqServiceExtensions
{
    public static IServiceCollection AddRabbitMq(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<RabbitMqOptions>(config.GetSection("RabbitMq"));
        services.AddSingleton<RabbitMqConnection>();
        services.AddSingleton<MessagePublisher>();
        return services;
    }
}