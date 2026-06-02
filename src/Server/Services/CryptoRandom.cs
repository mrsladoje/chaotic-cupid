using System.Security.Cryptography;

namespace Server.Services;

/// <summary>
/// Cryptographically-secure random source. Spec req. 3 mandates the <c>RNGCryptoServiceProvider</c>
/// class by name. That type is obsolete on .NET 8 (SYSLIB0023) but still functions cross-platform
/// (verified on macOS/.NET 8), so we use it directly — the obsolete warning is suppressed locally.
/// </summary>
internal static class CryptoRandom
{
#pragma warning disable SYSLIB0023 // RNGCryptoServiceProvider is obsolete; spec mandates this exact class.
    private static readonly RNGCryptoServiceProvider Rng = new();
#pragma warning restore SYSLIB0023

    /// <summary>
    /// Uniform integer in [minInclusive, maxInclusive], using rejection sampling so there is no
    /// modulo bias.
    /// </summary>
    public static int Next(int minInclusive, int maxInclusive)
    {
        if (maxInclusive < minInclusive)
            throw new ArgumentOutOfRangeException(nameof(maxInclusive));

        var range = (uint)(maxInclusive - minInclusive) + 1u;
        var limit = uint.MaxValue - (uint.MaxValue % range);
        var bytes = new byte[4];

        uint value;
        do
        {
            Rng.GetBytes(bytes);
            value = BitConverter.ToUInt32(bytes, 0);
        }
        while (value >= limit);

        return minInclusive + (int)(value % range);
    }
}
