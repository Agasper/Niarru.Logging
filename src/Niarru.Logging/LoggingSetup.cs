using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Niarru.Logging.Configuration;
using Niarru.Logging.Formatters;

namespace Niarru.Logging;

public static class LoggingSetup
{
    public static ILoggerFactory CreateLoggerFactory(IConfiguration configuration)
    {
        return LoggerFactory.Create(builder =>
        {
            builder.AddConfiguration(configuration.GetSection("Logging"));
            builder.AddNiarruLogging(configuration);
        });
    }

    public static ILoggingBuilder AddNiarruLogging(this ILoggingBuilder builder, IConfiguration configuration)
    {
        var section = configuration.GetSection($"Logging:{NiarruLoggingConfiguration.SectionName}");

        var customConfig = new NiarruLoggingConfiguration();
        section.Bind(customConfig);

        builder.Services.TryAddSingleton(TimeProvider.System);

        var formatterName = customConfig.Format == LogFormat.Json
            ? JsonLogFormatter.FormatterName
            : TextLogFormatter.FormatterName;

        builder.AddConsoleFormatter<TextLogFormatter, NiarruLoggingConfiguration>(options =>
        {
            section.Bind(options);
        });

        builder.AddConsoleFormatter<JsonLogFormatter, NiarruLoggingConfiguration>(options =>
        {
            section.Bind(options);
        });

        builder.AddConsole(options =>
        {
            options.FormatterName = formatterName;
        });

        return builder;
    }
}
