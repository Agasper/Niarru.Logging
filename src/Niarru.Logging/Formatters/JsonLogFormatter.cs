using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;
using Niarru.Logging.Configuration;

namespace Niarru.Logging.Formatters;

public class JsonLogFormatter : ConsoleFormatter
{
    public const string FormatterName = "niarru-json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly JsonSerializerOptions SerializationTestOptions = new()
    {
        WriteIndented = false,
        ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles,
        MaxDepth = 3,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly NiarruLoggingConfiguration _config;
    private readonly TimeProvider _timeProvider;

    public JsonLogFormatter(IOptionsMonitor<NiarruLoggingConfiguration> config, TimeProvider timeProvider)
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

        var logObject = new Dictionary<string, object?>
        {
            ["severity"] = GetSeverity(logEntry.LogLevel),
            ["message"] = message,
            ["timestamp"] = _timeProvider.GetUtcNow().ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ"),
            ["loggerName"] = logEntry.Category
        };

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

        var serializableScope = new Dictionary<string, object?>();
        foreach (var kvp in scope)
        {
            if (TryGetSerializableValue(kvp.Value, out var serializableValue))
                serializableScope[kvp.Key] = serializableValue;
        }

        if (serializableScope.Count > 0)
            logObject["scope"] = serializableScope;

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

            var serializableMeta = new Dictionary<string, object?>();
            foreach (var kvp in meta)
            {
                if (TryGetSerializableValue(kvp.Value, out var serializableValue))
                    serializableMeta[kvp.Key] = serializableValue;
            }

            if (serializableMeta.Count > 0)
                logObject["meta"] = serializableMeta;
        }

        if (logEntry.Exception != null)
        {
            var exceptionObject = new Dictionary<string, object?>
            {
                ["type"] = logEntry.Exception.GetType().FullName,
                ["message"] = logEntry.Exception.Message,
                ["stackTrace"] = logEntry.Exception.StackTrace
            };

            if (logEntry.Exception.InnerException != null)
            {
                exceptionObject["innerException"] = new Dictionary<string, object?>
                {
                    ["type"] = logEntry.Exception.InnerException.GetType().FullName,
                    ["message"] = logEntry.Exception.InnerException.Message,
                    ["stackTrace"] = logEntry.Exception.InnerException.StackTrace
                };
            }

            logObject["exception"] = exceptionObject;
        }

        textWriter.WriteLine(JsonSerializer.Serialize(logObject, JsonOptions));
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

    private bool TryGetSerializableValue(object? value, out object? serializableValue)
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
        catch (Exception ex)
        {
            var timestamp = _timeProvider.GetUtcNow().ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ");
            var escapedMessage = JsonEncodedText.Encode($"Serialization failed for {value.GetType().Name}: {ex}").ToString();
            var errorJson = $"{{\"severity\":\"ERROR\",\"message\":{escapedMessage},\"timestamp\":\"{timestamp}\",\"loggerName\":\"Niarru.Logging.Formatters.JsonLogFormatter\"}}";
            Console.Error.WriteLine(errorJson);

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
