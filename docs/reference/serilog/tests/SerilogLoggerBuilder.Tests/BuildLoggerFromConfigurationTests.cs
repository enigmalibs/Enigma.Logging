using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Xunit;

namespace SerilogLoggerBuilder.Tests;

/// <summary>
/// <c>BuildLoggerFromConfiguration</c> configures the logger entirely from the <c>Serilog</c> section of
/// an <see cref="IConfiguration"/> via <c>Serilog.Settings.Configuration</c>, ignoring any in-code sinks.
/// </summary>
public sealed class BuildLoggerFromConfigurationTests
{
    [Fact]
    public void BuildLoggerFromConfiguration_WritesToConfiguredFileSink()
    {
        string path = Path.Combine(Path.GetTempPath(), $"serilogbuilder-cfg-{Guid.NewGuid():N}.log");
        try
        {
            IConfiguration configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Serilog:Using:0"] = "Serilog.Sinks.File",
                    ["Serilog:MinimumLevel"] = "Verbose",
                    ["Serilog:WriteTo:0:Name"] = "File",
                    ["Serilog:WriteTo:0:Args:path"] = path,
                    ["Serilog:WriteTo:0:Args:outputTemplate"] = "{Message:lj}{NewLine}",
                })
                .Build();

            using (SerilogLoggerHandle handle = new SerilogLoggerProviderBuilder()
                       .BuildLoggerFromConfiguration("root", configuration))
            {
                handle.Logger.LogInformation("from-configuration");
            }

            Assert.True(File.Exists(path));
            Assert.Contains("from-configuration", File.ReadAllText(path));
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void BuildLoggerFromConfiguration_IgnoresInCodeSinks()
    {
        // A sink added in code must NOT receive events on the configuration path.
        CollectingSink inCodeSink = new();

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Serilog:MinimumLevel"] = "Verbose",
            })
            .Build();

        using (SerilogLoggerHandle handle = new SerilogLoggerProviderBuilder()
                   .AddSink(inCodeSink)
                   .BuildLoggerFromConfiguration("root", configuration))
        {
            handle.Logger.LogInformation("ignored-by-in-code-sink");
        }

        Assert.Empty(inCodeSink.Events);
    }
}
