using RabbitMQ.Client;
using System.Text.Json;
using Tanuki.AcademicPerformance.WebAPI.API;
using Tanuki.AcademicPerformance.WebAPI.Models.Providers.AppSettings;
using Tanuki.AcademicPerformance.WebAPI.Models.Services;
using Tanuki.AcademicPerformance.WebAPI.Providers;

namespace Tanuki.AcademicPerformance.WebAPI.Services;

public sealed class RabbitMqEmailPublisher : IEmailPublisher, IAsyncDisposable
{
    public const string QueueName = "email_notifications";

    private readonly AppSettings appSettings;
    private readonly ILogger<RabbitMqEmailPublisher> logger;
    private readonly SemaphoreSlim initLock = new(1, 1);

    private IConnection? connection;
    private IChannel? channel;

    public RabbitMqEmailPublisher(AppSettings appSettings, ILogger<RabbitMqEmailPublisher> logger)
    {
        this.appSettings = appSettings;
        this.logger = logger;
    }

    private async Task EnsureChannelAsync(CancellationToken cancellationToken)
    {
        if (!appSettings.RabbitMq.Enabled)
            throw new InvalidOperationException("RabbitMQ отключён в конфигурации (Settings:RabbitMq:Enabled = false).");

        if (channel is not null && channel.IsOpen)
            return;

        await initLock.WaitAsync(cancellationToken);
        try
        {
            if (channel is not null && channel.IsOpen)
                return;

            RabbitMq settings = appSettings.RabbitMq;

            ConnectionFactory factory = new()
            {
                HostName = settings.Hostname,
                Port = settings.Port,
                UserName = settings.Username,
                Password = settings.Password,
                VirtualHost = settings.VirtualHost
            };

            connection = await factory.CreateConnectionAsync(cancellationToken);
            channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

            await channel.QueueDeclareAsync(
                queue: QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken
            );

            logger.LogInformation("RabbitMQ publisher подключён к {Host}:{Port}, очередь '{Queue}' объявлена.",
                settings.Hostname, settings.Port, QueueName);
        }
        finally
        {
            initLock.Release();
        }
    }

    public async Task PublishAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        await EnsureChannelAsync(cancellationToken);

        byte[] body = JsonSerializer.SerializeToUtf8Bytes(message);

        BasicProperties properties = new()
        {
            DeliveryMode = DeliveryModes.Persistent,
            ContentType = "application/json",
            ContentEncoding = "utf-8"
        };

        await channel!.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: QueueName,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken
        );

        if (logger.IsEnabled(LogLevel.Debug))
            logger.LogDebug("Email поставлен в очередь: To={To}, Subject='{Subject}'", message.To, message.Subject);
    }

    public async ValueTask DisposeAsync()
    {
        if (channel is not null)
        {
            try { await channel.CloseAsync(); } catch { }
            channel.Dispose();
        }

        if (connection is not null)
        {
            try { await connection.CloseAsync(); } catch { }
            connection.Dispose();
        }

        initLock.Dispose();
    }
}
