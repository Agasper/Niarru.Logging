using Microsoft.Extensions.Logging.Console;

namespace Niarru.Logging.Configuration;

public class CustomLoggingConfiguration : ConsoleFormatterOptions
{
    public const string SectionName = "CustomLogging";

    public LogFormat Format { get; set; } = LogFormat.Text;

    public bool LogGrpcMessageBody { get; set; } = true;

    public bool IncludeMeta { get; set; } = false;
}
