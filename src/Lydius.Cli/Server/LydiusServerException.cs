namespace Lydius.Cli.Server;

/// <summary>The Lydius server could not be reached or returned an error.</summary>
public sealed class LydiusServerException : Exception
{
    public LydiusServerException()
    {
    }

    public LydiusServerException(string message)
        : base(message)
    {
    }

    public LydiusServerException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
