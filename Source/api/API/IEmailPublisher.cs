using Tanuki.AcademicPerformance.WebAPI.Models.Services;

namespace Tanuki.AcademicPerformance.WebAPI.API;

public interface IEmailPublisher
{
    Task PublishAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
