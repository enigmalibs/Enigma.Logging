namespace Enigma.Logging.Abstractions;

/// <summary>
/// An <see cref="ILoggerHandle"/> that can flush buffered log entries to its targets
/// without tearing the logger down. Implemented where the provider supports flush-without-close
/// (NLog). Serilog has no flush-without-close operation, so its handle does not implement this.
/// </summary>
public interface IFlushableLoggerHandle : ILoggerHandle
{
    /// <summary>Flush buffered log entries to their targets without disposing the logger.</summary>
    void Flush();
}
