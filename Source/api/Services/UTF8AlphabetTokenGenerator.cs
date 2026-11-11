using System.Security.Cryptography;
using System.Text;
using Tanuki.AcademicPerformance.WebAPI.API;

namespace Tanuki.AcademicPerformance.WebAPI.Services;

public sealed class UTF8AlphabetTokenGenerator : ITokenGenerator
{
    private const ushort RANDOM_BUFFER_SIZE = 128;
    private readonly RandomNumberGenerator randomNumberGenerator;

    private readonly byte[] alphabet;
    private readonly int alphabetLength;
    private readonly int maxRandomValue;

    [ThreadStatic]
    private static byte[]? threadStaticBuffer;

    public UTF8AlphabetTokenGenerator() : this("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789") { }

    public UTF8AlphabetTokenGenerator(string utf8Alphabet)
    {
        if (utf8Alphabet.Length <= 0)
            throw new ArgumentException(null, nameof(utf8Alphabet));

        alphabet = Encoding.UTF8.GetBytes(utf8Alphabet);
        alphabetLength = utf8Alphabet.Length;
        maxRandomValue = byte.MaxValue - ((byte.MaxValue + 1) % alphabetLength);
        randomNumberGenerator = RandomNumberGenerator.Create();
    }

    public ReadOnlySpan<byte> Generate(int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(length);

        if (threadStaticBuffer is null || threadStaticBuffer.Length < length)
            threadStaticBuffer = new byte[length];

        byte[] buffer = threadStaticBuffer;

        Span<byte> span = buffer.AsSpan(0, length);

        UpdateToken(span);

        return span;
    }

    private void UpdateToken(Span<byte> buffer)
    {
        Span<byte> randomBytes = stackalloc byte[RANDOM_BUFFER_SIZE];

        int i = 0;
        while (i < buffer.Length)
        {
            randomNumberGenerator.GetBytes(randomBytes);

            for (int j = 0; j < randomBytes.Length && i < buffer.Length; j++)
            {
                byte randomByte = randomBytes[j];

                if (randomByte > maxRandomValue)
                    continue;

                buffer[i++] = alphabet[randomByte % alphabetLength];
            }
        }
    }
}
