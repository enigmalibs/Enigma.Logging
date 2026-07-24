using System;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace SerilogLoggerBuilder.Tests;

/// <summary>
/// Every public entry point rejects null reference arguments with an
/// <see cref="ArgumentNullException"/> carrying the offending parameter name, rather than surfacing an
/// opaque <see cref="NullReferenceException"/>.
/// </summary>
public sealed class ArgumentValidationTests
{
    // --- SerilogLoggerProviderBuilder core methods ---

    [Fact]
    public void BuildLogger_NullName_ThrowsArgumentNullException()
    {
        SerilogLoggerProviderBuilder builder = new();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() => builder.BuildLogger(null!));
        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void BuildLoggerFromConfiguration_NullName_ThrowsArgumentNullException()
    {
        SerilogLoggerProviderBuilder builder = new();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => builder.BuildLoggerFromConfiguration(null!, new ConfigurationBuilder().Build()));
        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void BuildLoggerFromConfiguration_NullConfiguration_ThrowsArgumentNullException()
    {
        SerilogLoggerProviderBuilder builder = new();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => builder.BuildLoggerFromConfiguration("root", null!));
        Assert.Equal("configuration", ex.ParamName);
    }

    [Fact]
    public void AddSink_NullSink_ThrowsArgumentNullException()
    {
        SerilogLoggerProviderBuilder builder = new();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => builder.AddSink((Serilog.Core.ILogEventSink)null!));
        Assert.Equal("sink", ex.ParamName);
    }

    [Fact]
    public void AddSink_NullConfigureSink_ThrowsArgumentNullException()
    {
        SerilogLoggerProviderBuilder builder = new();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => builder.AddSink((Action<Serilog.Configuration.LoggerSinkConfiguration>)null!));
        Assert.Equal("configureSink", ex.ParamName);
    }

    [Fact]
    public void AddSink_Instance_NullLoggerNamePattern_ThrowsArgumentNullException()
    {
        SerilogLoggerProviderBuilder builder = new();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => builder.AddSink(new CollectingSink(), loggerNamePattern: null!));
        Assert.Equal("loggerNamePattern", ex.ParamName);
    }

    [Fact]
    public void AddSink_Delegate_NullLoggerNamePattern_ThrowsArgumentNullException()
    {
        SerilogLoggerProviderBuilder builder = new();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => builder.AddSink(writeTo => writeTo.Sink(new CollectingSink()), loggerNamePattern: null!));
        Assert.Equal("loggerNamePattern", ex.ParamName);
    }

    // --- Typed sink extension methods ---

    [Fact]
    public void AddConsole_NullBuilder_ThrowsArgumentNullException()
    {
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => ((SerilogLoggerProviderBuilder)null!).AddConsole());
        Assert.Equal("builder", ex.ParamName);
    }

    [Fact]
    public void AddDebug_NullBuilder_ThrowsArgumentNullException()
    {
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => ((SerilogLoggerProviderBuilder)null!).AddDebug());
        Assert.Equal("builder", ex.ParamName);
    }

    [Fact]
    public void AddFile_NullArguments_ThrowArgumentNullException()
    {
        SerilogLoggerProviderBuilder builder = new();

        Assert.Equal("builder", Assert.Throws<ArgumentNullException>(
            () => ((SerilogLoggerProviderBuilder)null!).AddFile("app.log")).ParamName);
        Assert.Equal("path", Assert.Throws<ArgumentNullException>(
            () => builder.AddFile(null!)).ParamName);
    }
}
