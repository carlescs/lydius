namespace Lydius.Analyzers.Sca.Lockfiles;

/// <summary>A lockfile exists but cannot be read.</summary>
public sealed class LockfileFormatException : Exception
{
    public LockfileFormatException()
    {
    }

    public LockfileFormatException(string message)
        : base(message)
    {
    }

    public LockfileFormatException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
