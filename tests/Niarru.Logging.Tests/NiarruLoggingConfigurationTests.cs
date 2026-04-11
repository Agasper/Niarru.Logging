using Niarru.Logging.Configuration;

namespace Niarru.Logging.Tests;

public class NiarruLoggingConfigurationTests
{
    [Fact]
    public void SectionName_IsNiarruLogging()
    {
        Assert.Equal("NiarruLogging", NiarruLoggingConfiguration.SectionName);
    }

    [Fact]
    public void Defaults_FormatIsText()
    {
        var config = new NiarruLoggingConfiguration();
        Assert.Equal(LogFormat.Text, config.Format);
    }

    [Fact]
    public void Defaults_IncludeMetaIsFalse()
    {
        var config = new NiarruLoggingConfiguration();
        Assert.False(config.IncludeMeta);
    }
}
