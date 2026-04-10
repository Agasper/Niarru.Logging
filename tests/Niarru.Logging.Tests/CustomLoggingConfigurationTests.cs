using Niarru.Logging.Configuration;

namespace Niarru.Logging.Tests;

public class CustomLoggingConfigurationTests
{
    [Fact]
    public void SectionName_IsCustomLogging()
    {
        Assert.Equal("CustomLogging", CustomLoggingConfiguration.SectionName);
    }

    [Fact]
    public void Defaults_FormatIsText()
    {
        var config = new CustomLoggingConfiguration();
        Assert.Equal(LogFormat.Text, config.Format);
    }

    [Fact]
    public void Defaults_LogGrpcMessageBodyIsTrue()
    {
        var config = new CustomLoggingConfiguration();
        Assert.True(config.LogGrpcMessageBody);
    }

    [Fact]
    public void Defaults_IncludeMetaIsFalse()
    {
        var config = new CustomLoggingConfiguration();
        Assert.False(config.IncludeMeta);
    }
}
