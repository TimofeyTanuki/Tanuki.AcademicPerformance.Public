namespace Tanuki.AcademicPerformance.WebAPI.API;

public interface IJwtTokenGenerator
{
    public string Generate(uint userId, string role, DateTime expiresAt);
}
