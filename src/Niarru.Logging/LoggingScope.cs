using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace Niarru.Logging;

public class LoggingScope : IReadOnlyDictionary<string, object?>
{
    private Dictionary<string, object?> _meta;

    private const string METHOD = "Method";
    private const string DURATION_MS = "DurationMs";
    private const string PEER = "Peer";
    private const string EXCEPTION_ID = "ExceptionId";
    private const string CONNECTION_ID = "ConnectionId";
    private const string USER_ID = "UserId";
    private const string STATUS_CODE = "StatusCode";

    public LoggingScope()
    {
        _meta = new Dictionary<string, object?>();
    }

    public LoggingScope(Dictionary<string, object?> meta)
    {
        _meta = meta ?? new Dictionary<string, object?>();
    }

    public static LoggingScope Empty => new();

    public LoggingScope AddCustom(string key, object? value)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Key cannot be null or whitespace.", nameof(key));

        _meta[key] = value;
        return this;
    }

    public LoggingScope AddMethod(string method)
    {
        _meta[METHOD] = method;
        return this;
    }

    public LoggingScope AddDuration(long durationMs)
    {
        _meta[DURATION_MS] = durationMs;
        return this;
    }

    public LoggingScope AddPeer(string peer)
    {
        _meta[PEER] = peer;
        return this;
    }

    public LoggingScope AddExceptionId(Guid exceptionId)
    {
        _meta[EXCEPTION_ID] = exceptionId.ToString();
        return this;
    }

    public LoggingScope AddConnectionId(string connectionId)
    {
        _meta[CONNECTION_ID] = connectionId;
        return this;
    }

    public LoggingScope AddUserId(string userId)
    {
        _meta[USER_ID] = userId;
        return this;
    }

    public LoggingScope AddStatusCode(string statusCode)
    {
        _meta[STATUS_CODE] = statusCode;
        return this;
    }

    public void MergeFrom(LoggingScope scope, bool overwrite = false)
    {
        if (scope._meta.Count == 0)
            return;

        foreach (var kvp in scope._meta)
        {
            if (overwrite || !_meta.ContainsKey(kvp.Key))
                _meta[kvp.Key] = kvp.Value;
        }
    }

    // IReadOnlyDictionary<string, object?> implementation
    public object? this[string key] => _meta[key];
    public IEnumerable<string> Keys => _meta.Keys;
    public IEnumerable<object?> Values => _meta.Values;
    public int Count => _meta.Count;
    public bool ContainsKey(string key) => _meta.ContainsKey(key);

    public bool TryGetValue(string key, [MaybeNullWhen(false)] out object? value)
        => _meta.TryGetValue(key, out value);

    public IEnumerator<KeyValuePair<string, object?>> GetEnumerator() => _meta.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override string ToString()
    {
        if (_meta.Count == 0)
            return "LoggingScope { Empty }";

        var items = string.Join(", ", _meta.Select(kvp => $"{kvp.Key}={kvp.Value}"));
        return $"LoggingScope {{ {items} }}";
    }
}
