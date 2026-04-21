using Microsoft.Extensions.Logging.Console;

namespace Niarru.Logging.Configuration;

public class NiarruLoggingConfiguration : ConsoleFormatterOptions
{
    public const string SectionName = "NiarruLogging";

    public LogFormat Format { get; set; } = LogFormat.Text;

    public bool IncludeMeta { get; set; } = false;

}
