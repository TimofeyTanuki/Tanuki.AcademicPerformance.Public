using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using Tanuki.AcademicPerformance.WebAPI.API;
using Tanuki.AcademicPerformance.WebAPI.Models.Providers.AppSettings;
using Tanuki.AcademicPerformance.WebAPI.Models.Services;
using Tanuki.AcademicPerformance.WebAPI.Providers;

namespace Tanuki.AcademicPerformance.WebAPI.Services;

public sealed class EmailConsumerBackgroundService(
    AppSettings appSettings,
    IEmailSender emailSender,
    ILogger<EmailConsumerBackgroundService> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        RabbitMq settings = appSettings.RabbitMq;

        ConnectionFactory factory = new()
        {
            HostName = settings.Hostname,
            Port = settings.Port,
            UserName = settings.Username,
            Password = settings.Password,
            VirtualHost = settings.VirtualHost
        };

        IConnection? connection = null;
        IChannel? channel = null;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                connection = await factory.CreateConnectionAsync(stoppingToken);
                channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

                await channel.QueueDeclareAsync(
                    queue: RabbitMqEmailPublisher.QueueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: stoppingToken
                );

                await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

                if (logger.IsEnabled(LogLevel.Information))
                    logger.LogInformation("Email consumer подключён к RabbitMQ {Host}:{Port}, слушает очередь '{Queue}'.", settings.Hostname, settings.Port, RabbitMqEmailPublisher.QueueName);

                AsyncEventingBasicConsumer consumer = new(channel);

                consumer.ReceivedAsync += async (_, eventArgs) =>
                {
                    try
                    {
                        EmailMessage? message = JsonSerializer.Deserialize<EmailMessage>(
                            Encoding.UTF8.GetString(eventArgs.Body.Span)
                        );

                        if (message is null)
                        {
                            logger.LogWarning("Получено пустое или невалидное сообщение из очереди.");
                            await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false);
                            return;
                        }

                        await emailSender.SendAsync(message, stoppingToken);
                        await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Ошибка обработки email из очереди.");
                        await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: true);
                    }
                };

                await channel.BasicConsumeAsync(
                    queue: RabbitMqEmailPublisher.QueueName,
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: stoppingToken
                );

                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Email consumer потерял соединение с RabbitMQ, переподключение через 5 сек...");

                if (channel is not null)
                {
                    try
                    {
                        await channel.CloseAsync(cancellationToken: stoppingToken);
                        channel.Dispose();
                    }
                    catch { }
                    channel = null;
                }

                if (connection is not null)
                {
                    try
                    {
                        await connection.CloseAsync(cancellationToken: stoppingToken);
                        connection.Dispose();
                    }
                    catch { }
                    connection = null;
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }

        if (channel is not null)
        {
            try
            {
                await channel.CloseAsync(cancellationToken: stoppingToken);
                channel.Dispose();
            }
            catch { }
        }

        if (connection is not null)
        {
            try
            {
                await connection.CloseAsync(cancellationToken: stoppingToken);
                connection.Dispose();
            }
            catch { }
        }

        logger.LogInformation("Email consumer остановлен.");
    }
}
