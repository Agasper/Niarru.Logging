# Niarru.Logging

[![NuGet](https://img.shields.io/nuget/v/Niarru.Logging.svg)](https://www.nuget.org/packages/Niarru.Logging)

A .NET 8 structured logging library for gRPC services. Console formatters (text and JSON), sensitive data redaction for protobuf messages, unified gRPC call logging, and abstract interceptor base classes for server and client sides.

## What Problem Does It Solve

Logging in gRPC services requires a lot of boilerplate:

- **Sensitive data** — protobuf messages often contain tokens, passwords, and secrets that must never appear in logs. You need per-field redaction that understands protobuf descriptors.
- **Structured output** — production needs JSON logs with consistent fields (severity, timestamp, scope), while development needs human-readable text. Switching between them should be a config change, not a code change.
- **gRPC call logging** — every unary call, streaming start/end, and packet sent/received should be logged with method name, duration, caller ID, and peer — but the transport layer shouldn't decide _how_ to log.
- **Interceptor boilerplate** — server-side interceptors repeat the same stopwatch/try-catch/log pattern for all 4 handler types. Only exception mapping and caller extraction differ between projects.

This library provides all of the above as a single NuGet package, with clean separation between transport (what happened) and logging (how to display it).

---

## Installation

```bash
dotnet add package Niarru.Logging
```

---

## Quick Start

```csharp
var builder = WebApplication.CreateBuilder(args);

// One call — formatters, GrpcLogger, and configuration are all registered
builder.Logging.AddNiarruLogging(builder.Configuration);
```

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Grpc": "Debug"
    },
    "CustomLogging": {
      "Format": "Text",
      "LogGrpcMessageBody": true,
      "IncludeMeta": false
    }
  }
}
```

For non-ASP.NET scenarios (console apps, game servers):

```csharp
using var loggerFactory = LoggingSetup.CreateLoggerFactory(configuration);
var logger = loggerFactory.CreateLogger("MyApp");
```

---

## Console Formatters

Two formatters, selected by `Format` in config:

| Formatter | Name | Best for |
|-----------|------|----------|
| `TextLogFormatter` | `niarru-text` | Development — human-readable |
| `JsonLogFormatter` | `niarru-json` | Production — structured, machine-parseable |

### Text Format

```
[2026-04-10 14:23:05.123456] [INFO] [MyService]: Processing request [Method=/api.MyService/GetUser, DurationMs=42]
```

### JSON Format

```json
{"severity":"INFO","message":"Processing request","timestamp":"2026-04-10T14:23:05.1234567Z","loggerName":"MyApp.MyService","scope":{"Method":"/api.MyService/GetUser","DurationMs":42}}
```

Both formatters:
- Accept `TimeProvider` for testability (registered automatically, defaults to `TimeProvider.System`)
- Filter non-serializable values (delegates, `Type` objects) gracefully
- Support `IncludeMeta` — when `true`, structured log parameters appear in a separate `meta` field
- Distinguish `LoggingScope` data (goes to `scope`) from other scope types

---

## Configuration

`CustomLoggingConfiguration` extends `ConsoleFormatterOptions`:

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `Format` | `LogFormat` | `Text` | `Text` or `Json` |
| `LogGrpcMessageBody` | `bool` | `true` | Log request/response bodies in gRPC calls. Set to `false` in production to reduce log volume |
| `IncludeMeta` | `bool` | `false` | Include structured log parameters in a separate `meta` field |

Config section: `Logging:CustomLogging`

```json
{
  "Logging": {
    "CustomLogging": {
      "Format": "Json",
      "LogGrpcMessageBody": false,
      "IncludeMeta": true
    }
  }
}
```

---

## LoggingScope

A mutable, chainable scope for structured logging metadata. Only contains generic keys — domain-specific keys are added via extension methods in each project.

```csharp
var scope = new LoggingScope()
    .AddMethod("/api.MyService/GetUser")
    .AddDuration(42)
    .AddUserId("user-123")
    .AddPeer("192.168.1.1");

using (_logger.BeginScope(scope))
{
    _logger.LogInformation("Request processed");
}
```

Built-in keys: `Method`, `DurationMs`, `Peer`, `ExceptionId`, `ConnectionId`, `UserId`, `StatusCode`. For anything else — `AddCustom(key, value)`.

### Extending with Domain-Specific Keys

Add extension methods in your project:

```csharp
public static class GameLoggingScopeExtensions
{
    public static LoggingScope AddRoomId(this LoggingScope scope, string roomId)
        => scope.AddCustom("RoomId", roomId);

    public static LoggingScope AddActorId(this LoggingScope scope, int actorId)
        => scope.AddCustom("ActorId", actorId);
}
```

### Merging Scopes

```csharp
var baseScope = new LoggingScope().AddMethod("Test");
var extra = new LoggingScope().AddPeer("127.0.0.1");
baseScope.MergeFrom(extra);                  // adds new keys, keeps existing
baseScope.MergeFrom(extra, overwrite: true);  // overwrites conflicts
```

---

## Sensitive Data Redaction

`SensitiveDataRedactor.Redact(object?)` — automatic protobuf-aware redaction:

- Fields containing `token`, `secret`, `password`, `credential`, `ticket` (case-insensitive) → `[REDACTED]`
- Exceptions: `tokenType`, `token_type` are NOT redacted
- Nested protobuf messages — recursive redaction
- Non-protobuf objects — `ToString()` with 16 KB size limit (`[TOO LARGE]`)
- Descriptor cache — per-type field list cached in `ConcurrentDictionary`

```csharp
// Input protobuf message:
// { "userId": "123", "accessToken": "eyJhb...", "tokenType": "Bearer" }

var redacted = SensitiveDataRedactor.Redact(authRequest);
// { "userId": "123", "accessToken": "[REDACTED]", "tokenType": "Bearer" }
```

---

## GrpcLogger

Unified gRPC logging service — one class for all call types. Registered as a singleton by `AddNiarruLogging()`.

### Unary Calls

```csharp
// Successful call
_grpcLogger.LogUnaryCall(method, request, response, durationMs, callerId, peer);

// Error
_grpcLogger.LogUnaryError(method, request, exception, exceptionId, durationMs, callerId, peer);
```

### Streaming (unified with prefix)

```csharp
_grpcLogger.LogStreamingStart("Server streaming", method, peer);
_grpcLogger.LogStreamingEnd("Server streaming", method, durationMs, callerId, peer);
_grpcLogger.LogStreamingError("Server streaming", method, ex, exceptionId, durationMs, callerId, peer);
```

### Stream Packets

```csharp
_grpcLogger.LogStreamPacketSent(method, message);
_grpcLogger.LogStreamPacketReceived(method, message);
```

All methods:
- Check `_logger.IsEnabled()` before any work
- Apply `SensitiveDataRedactor.Redact()` to message bodies
- Respect `LogGrpcMessageBody` — when `false`, log only type names
- Attach `LoggingScope` with method, duration, peer, caller, exception ID

---

## Interceptor Base Classes

### GrpcLoggingInterceptorBase — Server Side

Abstract interceptor handling all 4 handler types (Unary, ServerStreaming, ClientStreaming, DuplexStreaming). Provides stopwatch, try/catch, logging via `GrpcLogger`, and `IsNormalShutdownException` detection.

Two abstract methods to implement per project:

```csharp
public sealed class GrpcLoggingInterceptor : GrpcLoggingInterceptorBase
{
    public GrpcLoggingInterceptor(GrpcLogger grpcLogger) : base(grpcLogger) { }

    protected override string? GetCallerId(ServerCallContext context)
        => context.UserState.TryGetValue("UserId", out var v) ? v?.ToString() : null;

    protected override RpcException CreateRpcException(Exception ex, Guid exceptionId)
    {
        var metadata = new Metadata { { "exception-id", exceptionId.ToString() } };

        if (ex is MyGrpcException grpcEx)
            return new RpcException(new Status(grpcEx.StatusCode, grpcEx.Message), metadata);

        return new RpcException(new Status(StatusCode.Internal, "Internal server error"), metadata);
    }
}
```

`IsNormalShutdownException` is `virtual` — override to customize which exceptions are silently ignored during shutdown (default: `OperationCanceledException`, `RpcException(Cancelled)`, `IOException("request was aborted")`).

### GrpcClientLoggingInterceptorBase — Client Side

Abstract interceptor for outgoing calls. Logs unary calls (request + response + duration), streaming starts. Does not wrap streams (incompatible with GrpcWebSocketBridge and similar transports).

```csharp
public sealed class GrpcClientLoggingInterceptor : GrpcClientLoggingInterceptorBase
{
    public GrpcClientLoggingInterceptor(GrpcLogger grpcLogger) : base(grpcLogger) { }
}
```

Extracts `exception-id` from `RpcException` trailers automatically for error correlation.

---

## Integration with Niarru.GrpcStreamingUtils

When used together with [Niarru.GrpcStreamingUtils](https://www.nuget.org/packages/Niarru.GrpcStreamingUtils), stream packet logging is handled via `StreamConnectionFactory`:

```csharp
// Register in DI
services.AddSingleton<StreamConnectionFactory>();

// Server side — method name extracted from ServerCallContext
var ctx = _factory.CreateContext(context);
var connection = new MyServerConnection(requestStream, responseStream,
    timeProvider, context.CancellationToken, logger,
    connectionContext: ctx);

// Client side — method name extracted from the call via reflection
var stream = _grpcClient.Subscribe(ct);
var ctx = _factory.CreateContext(stream);
var connection = new MyClientConnection(stream, timeProvider, logger,
    connectionContext: ctx);
```

`StreamConnectionFactory` resolves `GrpcLogger` from DI. `CreateContext` overloads:

| Method | Use case | Method name source |
|--------|----------|-------------------|
| `CreateContext(ServerCallContext)` | Server connections | `callContext.Method` |
| `CreateContext(AsyncDuplexStreamingCall)` | Client connections | Auto-extracted via reflection from gRPC call state |
| `CreateContext(string)` | Fallback / manual | Explicit string |

Without `StreamConnectionFactory` — pass no `connectionContext`, packet logging is skipped, infrastructure logging (`_logger`) still works.

---

## DI Registration

`AddNiarruLogging(ILoggingBuilder, IConfiguration)` registers:

- `TextLogFormatter` and `JsonLogFormatter` (selected by config)
- `CustomLoggingConfiguration` options binding
- `GrpcLogger` as singleton
- `TimeProvider.System` (if not already registered)

For interceptors — register in your project:

```csharp
// Server interceptor
services.AddGrpc(options =>
{
    options.Interceptors.Add<GrpcLoggingInterceptor>();
});

// Client interceptor
services.AddGrpcClient<MyService.MyServiceClient>(...)
    .AddInterceptor<GrpcClientLoggingInterceptor>();
```

---

## Requirements

- .NET 8.0+
- Google.Protobuf 3.29.6+
- Grpc.Core.Api 2.70.0+

## License

MIT
