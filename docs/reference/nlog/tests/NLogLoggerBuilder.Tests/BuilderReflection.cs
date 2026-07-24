using System.Reflection;
using Microsoft.Extensions.Logging;
using NLog.Config;
using Xunit;

namespace NLogLoggerBuilder.Tests;

/// <summary>
/// Test-only access to private members of the builder and its <see cref="NLogLoggerHandle"/>.
/// These helpers reach the private <c>ConvertToNLogLevel</c> method, the <c>_loggingConfiguration</c>
/// field, and the handle's owned <c>_logFactory</c> via reflection and assert on their public NLog
/// surface.
/// </summary>
internal static class BuilderReflection
{
    internal static NLog.LogLevel ConvertToNLogLevel(LogLevel level)
    {
        MethodInfo? method = typeof(NLogLoggerProviderBuilder).GetMethod(
            "ConvertToNLogLevel",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);

        object? result = method.Invoke(null, [level]);
        Assert.NotNull(result);
        return (NLog.LogLevel)result;
    }

    internal static LoggingConfiguration GetLoggingConfiguration(NLogLoggerProviderBuilder builder)
    {
        FieldInfo? field = typeof(NLogLoggerProviderBuilder).GetField(
            "_loggingConfiguration",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(field);

        object? value = field.GetValue(builder);
        Assert.NotNull(value);
        return (LoggingConfiguration)value;
    }

    internal static NLog.LogFactory GetLogFactory(NLogLoggerHandle handle)
    {
        FieldInfo? field = typeof(NLogLoggerHandle).GetField(
            "_logFactory",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(field);

        object? value = field.GetValue(handle);
        Assert.NotNull(value);
        return (NLog.LogFactory)value;
    }
}
