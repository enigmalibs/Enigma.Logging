using System;
using NLog.Targets;
using Xunit;

namespace NLogLoggerBuilder.Tests;

/// <summary>
/// Every public entry point rejects null reference arguments with an
/// <see cref="ArgumentNullException"/> carrying the offending parameter name, rather than surfacing
/// an opaque <see cref="NullReferenceException"/> (CODE-REVIEW-001 finding M3).
/// </summary>
public sealed class ArgumentValidationTests
{
    // --- NLogLoggerProviderBuilder core methods ---

    [Fact]
    public void BuildLogger_NullName_ThrowsArgumentNullException()
    {
        NLogLoggerProviderBuilder builder = new();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() => builder.BuildLogger(null!));
        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void BuildLoggerFromConfigFile_NullName_ThrowsArgumentNullException()
    {
        NLogLoggerProviderBuilder builder = new();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => builder.BuildLoggerFromConfigFile(null!, "nlog.config"));
        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void BuildLoggerFromConfigFile_NullConfigFilePath_ThrowsArgumentNullException()
    {
        NLogLoggerProviderBuilder builder = new();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => builder.BuildLoggerFromConfigFile("root", null!));
        Assert.Equal("configFilePath", ex.ParamName);
    }

    [Fact]
    public void AddTarget_NullTarget_ThrowsArgumentNullException()
    {
        NLogLoggerProviderBuilder builder = new();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => builder.AddTarget<NullTarget>(null!));
        Assert.Equal("target", ex.ParamName);
    }

    [Fact]
    public void AddTargetWithConfiguration_NullTarget_ThrowsArgumentNullException()
    {
        NLogLoggerProviderBuilder builder = new();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => builder.AddTargetWithConfiguration<NullTarget>(null!, _ => { }));
        Assert.Equal("target", ex.ParamName);
    }

    [Fact]
    public void AddTargetWithConfiguration_NullConfig_ThrowsArgumentNullException()
    {
        NLogLoggerProviderBuilder builder = new();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => builder.AddTargetWithConfiguration(new NullTarget("t"), null!));
        Assert.Equal("config", ex.ParamName);
    }

    [Fact]
    public void AddTarget_NullLoggerNamePattern_ThrowsArgumentNullException()
    {
        NLogLoggerProviderBuilder builder = new();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => builder.AddTarget(new NullTarget("t"), loggerNamePattern: null!));
        Assert.Equal("loggerNamePattern", ex.ParamName);
    }

    [Fact]
    public void AddTargetWithConfiguration_NullLoggerNamePattern_ThrowsArgumentNullException()
    {
        NLogLoggerProviderBuilder builder = new();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => builder.AddTargetWithConfiguration(new NullTarget("t"), _ => { }, loggerNamePattern: null!));
        Assert.Equal("loggerNamePattern", ex.ParamName);
    }

    // --- Target extension methods (one test per extension, covering builder/name/config) ---

    [Fact]
    public void AddColoredConsoleTarget_NullArguments_ThrowArgumentNullException()
    {
        NLogLoggerProviderBuilder builder = new();

        Assert.Equal("builder", Assert.Throws<ArgumentNullException>(
            () => ((NLogLoggerProviderBuilder)null!).AddColoredConsoleTarget("c", _ => { })).ParamName);
        Assert.Equal("name", Assert.Throws<ArgumentNullException>(
            () => builder.AddColoredConsoleTarget(null!, _ => { })).ParamName);
        Assert.Equal("config", Assert.Throws<ArgumentNullException>(
            () => builder.AddColoredConsoleTarget("c", null!)).ParamName);
    }

    [Fact]
    public void AddConsoleTarget_NullArguments_ThrowArgumentNullException()
    {
        NLogLoggerProviderBuilder builder = new();

        Assert.Equal("builder", Assert.Throws<ArgumentNullException>(
            () => ((NLogLoggerProviderBuilder)null!).AddConsoleTarget("c", _ => { })).ParamName);
        Assert.Equal("name", Assert.Throws<ArgumentNullException>(
            () => builder.AddConsoleTarget(null!, _ => { })).ParamName);
        Assert.Equal("config", Assert.Throws<ArgumentNullException>(
            () => builder.AddConsoleTarget("c", null!)).ParamName);
    }

    [Fact]
    public void AddDatabaseTarget_NullArguments_ThrowArgumentNullException()
    {
        NLogLoggerProviderBuilder builder = new();

        Assert.Equal("builder", Assert.Throws<ArgumentNullException>(
            () => ((NLogLoggerProviderBuilder)null!).AddDatabaseTarget("db", _ => { })).ParamName);
        Assert.Equal("name", Assert.Throws<ArgumentNullException>(
            () => builder.AddDatabaseTarget(null!, _ => { })).ParamName);
        Assert.Equal("config", Assert.Throws<ArgumentNullException>(
            () => builder.AddDatabaseTarget("db", null!)).ParamName);
    }

    [Fact]
    public void AddDebugSystemTarget_NullArguments_ThrowArgumentNullException()
    {
        NLogLoggerProviderBuilder builder = new();

        Assert.Equal("builder", Assert.Throws<ArgumentNullException>(
            () => ((NLogLoggerProviderBuilder)null!).AddDebugSystemTarget("dbg", _ => { })).ParamName);
        Assert.Equal("name", Assert.Throws<ArgumentNullException>(
            () => builder.AddDebugSystemTarget(null!, _ => { })).ParamName);
        Assert.Equal("config", Assert.Throws<ArgumentNullException>(
            () => builder.AddDebugSystemTarget("dbg", null!)).ParamName);
    }

    [Fact]
    public void AddFileTarget_NullArguments_ThrowArgumentNullException()
    {
        NLogLoggerProviderBuilder builder = new();

        Assert.Equal("builder", Assert.Throws<ArgumentNullException>(
            () => ((NLogLoggerProviderBuilder)null!).AddFileTarget("f", _ => { })).ParamName);
        Assert.Equal("name", Assert.Throws<ArgumentNullException>(
            () => builder.AddFileTarget(null!, _ => { })).ParamName);
        Assert.Equal("config", Assert.Throws<ArgumentNullException>(
            () => builder.AddFileTarget("f", null!)).ParamName);
    }
}
