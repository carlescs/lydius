namespace VulnerableApp.Memory;

public static class Buffers
{
    public static byte Checksum(int length)
    {
        Span<byte> buffer = stackalloc byte[length];
        return buffer.Length > 0 ? buffer[0] : (byte)0;
    }

    public static int SumChunks(int chunks)
    {
        var total = 0;
        for (var i = 0; i < chunks; i++)
        {
            Span<byte> scratch = stackalloc byte[64];
            total += scratch.Length;
        }

        return total;
    }

    // Safe: fixed stackalloc outside a loop, and runtime length guarded by an upper bound.
    public static int BoundedChecksum(int length)
    {
        Span<byte> header = stackalloc byte[32];
        Span<byte> payload = length <= 256 ? stackalloc byte[length] : new byte[length];
        return header.Length + payload.Length;
    }
}
