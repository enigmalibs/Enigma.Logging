using System;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace SerilogLoggerBuilder.Tests;

/// <summary>
/// The builder is single-use: once a logger has been built the builder is sealed. Adding a further
/// sink or calling a <c>Build*</c> method again throws <see cref="InvalidOperationException"/> rather
/// than silently no-oping or re-reading configuration onto the already-built logger.
/// </summary>
public sealed class BuildOnceGuardTests
{
    [Fact]
    public void AddSink_Instance_AfterBuild_ThrowsInvalidOperationException()
    {
        SerilogLoggerProviderBuilder builder = new();
        using SerilogLoggerHandle handle = builder.AddSink(new CollectingSink()).BuildLogger("test");

        Assert.Throws<InvalidOperationException>(() => builder.AddSink(new CollectingSink()));
    }

    [Fact]
    public void AddSink_Delegate_AfterBuild_ThrowsInvalidOperationException()
    {
        SerilogLoggerProviderBuilder builder = new();
        using SerilogLoggerHandle handle = builder.AddSink(new CollectingSink()).BuildLogger("test");

        Assert.Throws<InvalidOperationException>(
            () => builder.AddSink(writeTo => writeTo.Sink(new CollectingSink())));
    }

    [Fact]
    public void AddSinkExtension_AfterBuild_ThrowsInvalidOperationException()
    {
        // Proves the guard also fires through the typed extension → AddSink delegation path.
        SerilogLoggerProviderBuilder builder = new();
        using SerilogLoggerHandle handle = builder.AddSink(new CollectingSink()).BuildLogger("test");

        Assert.Throws<InvalidOperationException>(() => builder.AddConsole());
    }

    [Fact]
    public void BuildLogger_CalledTwice_ThrowsInvalidOperationException()
    {
        SerilogLoggerProviderBuilder builder = new();
        using SerilogLoggerHandle handle = builder.AddSink(new CollectingSink()).BuildLogger("test");

        Assert.Throws<InvalidOperationException>(() => builder.BuildLogger("again"));
    }

    [Fact]
    public void BuildLoggerFromConfiguration_AfterBuild_ThrowsInvalidOperationException()
    {
        // The guard fires before any configuration is read, so an empty configuration is enough.
        SerilogLoggerProviderBuilder builder = new();
        using SerilogLoggerHandle handle = builder.AddSink(new CollectingSink()).BuildLogger("test");

        Assert.Throws<InvalidOperationException>(
            () => builder.BuildLoggerFromConfiguration("again", new ConfigurationBuilder().Build()));
    }
}
