using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Niarru.Logging.Tests;

public class LoggingSetupTests
{
    [Fact]
    public void CreateLoggerFactory_ReturnsWorkingFactory()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Logging:LogLevel:Default"] = "Information"
            })
            .Build();

        using var factory = LoggingSetup.CreateLoggerFactory(config);
        var logger = factory.CreateLogger("Test");

        Assert.NotNull(logger);
    }

    [Fact]
    public void CreateLoggerFactory_WithJsonFormat_ReturnsFactory()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Logging:LogLevel:Default"] = "Debug",
                ["Logging:CustomLogging:Format"] = "Json"
            })
            .Build();

        using var factory = LoggingSetup.CreateLoggerFactory(config);
        var logger = factory.CreateLogger("Test");

        Assert.NotNull(logger);
    }

    [Fact]
    public void AddNiarruLogging_ConfiguresConsoleFormatters()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Logging:CustomLogging:Format"] = "Text",
                ["Logging:CustomLogging:IncludeMeta"] = "true"
            })
            .Build();

        using var factory = LoggerFactory.Create(builder =>
        {
            builder.AddNiarruLogging(config);
        });

        var logger = factory.CreateLogger("Test");
        Assert.NotNull(logger);
    }
}
