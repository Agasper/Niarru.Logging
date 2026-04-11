using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;
using Niarru.Logging.Configuration;

namespace Niarru.Logging.Formatters;

public class TextLogFormatter : ConsoleFormatter
{
    public const string FormatterName = "niarru-text";

    private static readonly JsonSerializerOptions SerializationTestOptions = new()
    {
        WriteIndented = false,
        ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles,
        MaxDepth = 3
    };

    private readonly NiarruLoggingConfiguration _config;
    private readonly TimeProvider _timeProvider;

    public TextLogFormatter(IOptionsMonitor<NiarruLoggingConfiguration> config, TimeProvider timeProvider)
        : base(FormatterName)
    {
        _config = config.CurrentValue;
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public override void Write<TState>(
        in LogEntry<TState> logEntry,
        IExternalScopeProvider? scopeProvider,
        TextWriter textWriter)
    {
        var message = logEntry.Formatter(logEntry.State, logEntry.Exception);
        if (string.IsNullOrEmpty(message))
            return;

        var sb = new StringBuilder();

        var timestamp = _timeProvider.GetUtcNow().ToString("yyyy-MM-dd HH:mm:ss.ffffff");
        sb.Append('[');
        sb.Append(timestamp);
        sb.Append("] ");

        sb.Append('[');
        sb.Append(GetSeverity(logEntry.LogLevel));
        sb.Append("] ");

        sb.Append('[');
        sb.Append(GetShortLoggerName(logEntry.Category));
        sb.Append("]: ");

        sb.Append(message);

        var scope = new Dictionary<string, object?>();
        var otherScopeData = new Dictionary<string, object?>();

        if (scopeProvider != null)
        {
            scopeProvider.ForEachScope((scopeItem, state) =>
            {
                if (scopeItem is LoggingScope loggingScope)
                {
                    foreach (var kvp in loggingScope)
                        state.scope[kvp.Key] = kvp.Value;
                }
                else if (scopeItem is IReadOnlyDictionary<string, object?> dict)
                {
                    foreach (var kvp in dict)
                    {
                        if (!state.otherScopeData.ContainsKey(kvp.Key))
                            state.otherScopeData[kvp.Key] = kvp.Value;
                    }
                }
                else if (scopeItem is IEnumerable<KeyValuePair<string, object?>> enumerable)
                {
                    foreach (var kvp in enumerable)
                    {
                        if (!state.otherScopeData.ContainsKey(kvp.Key))
                            state.otherScopeData[kvp.Key] = kvp.Value;
                    }
                }
            }, (scope, otherScopeData));
        }

        if (scope.Count > 0)
        {
            sb.Append(" [");
            sb.Append(FormatKeyValuePairs(scope));
            sb.Append(']');
        }

        if (_config.IncludeMeta)
        {
            var meta = new Dictionary<string, object?>();

            foreach (var kvp in otherScopeData)
                meta[kvp.Key] = kvp.Value;

            if (logEntry.State is IReadOnlyList<KeyValuePair<string, object>> stateList)
            {
                foreach (var kvp in stateList)
                {
                    if (kvp.Key == "{OriginalFormat}")
                        continue;
                    if (!meta.ContainsKey(kvp.Key))
                        meta[kvp.Key] = kvp.Value;
                }
            }

            if (meta.Count > 0)
            {
                sb.Append(" [");
                sb.Append(FormatKeyValuePairs(meta));
                sb.Append(']');
            }
        }

        textWriter.WriteLine(sb.ToString());

        if (logEntry.Exception != null)
            WriteException(textWriter, logEntry.Exception, 0);
    }

    private static void WriteException(TextWriter textWriter, Exception exception, int depth)
    {
        var prefix = depth > 0 ? "Inner Exception: " : "Exception: ";
        textWriter.WriteLine($"{prefix}{exception.GetType().Name} - {exception.Message}");

        if (!string.IsNullOrWhiteSpace(exception.StackTrace))
            textWriter.WriteLine(exception.StackTrace);

        if (exception.InnerException != null)
            WriteException(textWriter, exception.InnerException, depth + 1);
    }

    private string FormatKeyValuePairs(Dictionary<string, object?> dict)
    {
        var parts = new List<string>();
        foreach (var kvp in dict)
        {
            if (TryGetSerializableValue(kvp.Value, out var serializableValue))
                parts.Add($"{kvp.Key}={FormatValue(serializableValue)}");
        }
        return string.Join(", ", parts);
    }

    private static string FormatValue(object? value)
    {
        if (value == null) return "null";
        if (value is string str) return str;
        if (value is DateTime dt) return dt.ToString("yyyy-MM-dd HH:mm:ss.ffffff");
        if (value is DateTimeOffset dto) return dto.ToString("yyyy-MM-dd HH:mm:ss.ffffff");
        return value.ToString() ?? "null";
    }

    private static string GetShortLoggerName(string? loggerName)
    {
        if (string.IsNullOrEmpty(loggerName))
            return "Unknown";

        var lastDotIndex = loggerName.LastIndexOf('.');
        return lastDotIndex >= 0 && lastDotIndex < loggerName.Length - 1
            ? loggerName[(lastDotIndex + 1)..]
            : loggerName;
    }

    private static string GetSeverity(LogLevel logLevel) => logLevel switch
    {
        LogLevel.Trace => "TRACE",
        LogLevel.Debug => "DEBUG",
        LogLevel.Information => "INFO",
        LogLevel.Warning => "WARN",
        LogLevel.Error => "ERROR",
        LogLevel.Critical => "FATAL",
        _ => "INFO"
    };

    internal static bool TryGetSerializableValue(object? value, out object? serializableValue)
    {
        serializableValue = null;

        if (value == null)
        {
            serializableValue = null;
            return true;
        }

        var type = value.GetType();

        if (value is Type) return false;
        if (value is Delegate) return false;

        if (type.IsPrimitive || value is string || value is decimal
            || value is DateTime || value is DateTimeOffset
            || value is Guid || value is TimeSpan)
        {
            serializableValue = value;
            return true;
        }

        if (type.IsEnum)
        {
            serializableValue = value;
            return true;
        }

        try
        {
            JsonSerializer.Serialize(value, SerializationTestOptions);
            serializableValue = value;
            return true;
        }
        catch
        {
            try
            {
                serializableValue = value.ToString();
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
