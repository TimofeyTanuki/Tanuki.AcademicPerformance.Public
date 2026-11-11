using Tanuki.AcademicPerformance.WebAPI.Models.Services;

namespace Tanuki.AcademicPerformance.WebAPI.API;

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
