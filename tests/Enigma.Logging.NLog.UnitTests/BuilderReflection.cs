using System.Reflection;
using Microsoft.Extensions.Logging;
using NLog.Config;
using Xunit;

namespace Enigma.Logging.NLog.UnitTests;

/// <summary>
/// Test-only access to private members of the builder and its <see cref="LoggerHandle"/>.
/// These helpers reach the private <c>ConvertToNLogLevel</c> method, the <c>_loggingConfiguration</c>
/// field, and the handle's owned <c>_logFactory</c> via reflection and assert on their public NLog
/// surface.
/// </summary>
internal static class BuilderReflection
{
    internal static global::NLog.LogLevel ConvertToNLogLevel(LogLevel level)
    {
        MethodInfo? method = typeof(LoggerProviderBuilder).GetMethod(
            "ConvertToNLogLevel",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);

        object? result = method.Invoke(null, [level]);
        Assert.NotNull(result);
        return (global::NLog.LogLevel)result;
    }

    internal static LoggingConfiguration GetLoggingConfiguration(LoggerProviderBuilder builder)
    {
        FieldInfo? field = typeof(LoggerProviderBuilder).GetField(
            "_loggingConfiguration",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(field);

        object? value = field.GetValue(builder);
        Assert.NotNull(value);
        return (LoggingConfiguration)value;
    }

    internal static global::NLog.LogFactory GetLogFactory(LoggerHandle handle)
    {
        FieldInfo? field = typeof(LoggerHandle).GetField(
            "_logFactory",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(field);

        object? value = field.GetValue(handle);
        Assert.NotNull(value);
        return (global::NLog.LogFactory)value;
    }
}
