using System;
using NLog.Targets;
using Xunit;

namespace Enigma.Logging.NLog.UnitTests;

/// <summary>
/// The builder is single-use: once a logger has been built the builder is sealed. Adding a further
/// target or calling a <c>Build*</c> method again throws <see cref="InvalidOperationException"/> rather
/// than silently no-oping or re-loading configuration onto the already-built factory
/// (CODE-REVIEW-001 finding M4).
/// </summary>
public sealed class BuildOnceGuardTests
{
    [Fact]
    public void AddTarget_AfterBuild_ThrowsInvalidOperationException()
    {
        LoggerProviderBuilder builder = new();
        using LoggerHandle handle = builder.AddTarget(new NullTarget("first")).BuildLogger("test");

        Assert.Throws<InvalidOperationException>(() => builder.AddTarget(new NullTarget("second")));
    }

    [Fact]
    public void AddTargetWithConfiguration_AfterBuild_ThrowsInvalidOperationException()
    {
        LoggerProviderBuilder builder = new();
        using LoggerHandle handle = builder.AddTarget(new NullTarget("first")).BuildLogger("test");

        Assert.Throws<InvalidOperationException>(
            () => builder.AddTargetWithConfiguration(new NullTarget("second"), _ => { }));
    }

    [Fact]
    public void AddTargetExtension_AfterBuild_ThrowsInvalidOperationException()
    {
        // Proves the guard also fires through the extension → AddTargetWithConfiguration delegation path.
        LoggerProviderBuilder builder = new();
        using LoggerHandle handle = builder.AddTarget(new NullTarget("first")).BuildLogger("test");

        Assert.Throws<InvalidOperationException>(() => builder.AddConsoleTarget("second", _ => { }));
    }

    [Fact]
    public void BuildLogger_CalledTwice_ThrowsInvalidOperationException()
    {
        LoggerProviderBuilder builder = new();
        using LoggerHandle handle = builder.AddTarget(new NullTarget("first")).BuildLogger("test");

        Assert.Throws<InvalidOperationException>(() => builder.BuildLogger("again"));
    }

    [Fact]
    public void BuildLoggerFromConfigFile_AfterBuild_ThrowsInvalidOperationException()
    {
        // The guard fires before any file access, so no real config file is needed.
        LoggerProviderBuilder builder = new();
        using LoggerHandle handle = builder.AddTarget(new NullTarget("first")).BuildLogger("test");

        Assert.Throws<InvalidOperationException>(() => builder.BuildLoggerFromConfigFile("again", "nlog.config"));
    }
}
