namespace Tanuki.AcademicPerformance.WebAPI.API;

public interface ITokenGenerator
{
    public ReadOnlySpan<byte> Generate(int length);
}
