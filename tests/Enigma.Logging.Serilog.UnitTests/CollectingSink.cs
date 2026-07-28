using System.Collections.Generic;
using Serilog.Core;
using Serilog.Events;

namespace Enigma.Logging.Serilog.UnitTests;

/// <summary>
/// In-memory <see cref="ILogEventSink"/> that captures every <see cref="LogEvent"/> it receives, so
/// behavioral tests can assert on exactly what reached the sink after the builder's per-sink level and
/// logger-name filter. Tests drive it on a single thread, so no synchronization is needed.
/// </summary>
internal sealed class CollectingSink : ILogEventSink
{
    private readonly List<LogEvent> _events = new();

    public IReadOnlyList<LogEvent> Events => _events;

    public void Emit(LogEvent logEvent) => _events.Add(logEvent);
}
