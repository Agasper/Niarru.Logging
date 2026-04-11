using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Niarru.Logging.Configuration;
using Niarru.Logging.Formatters;

namespace Niarru.Logging.Tests;

public class FormatterTests
{
    private static IOptionsMonitor<NiarruLoggingConfiguration> CreateOptionsMonitor(NiarruLoggingConfiguration? config = null)
    {
        config ??= new NiarruLoggingConfiguration();
        var monitor = Substitute.For<IOptionsMonitor<NiarruLoggingConfiguration>>();
        monitor.CurrentValue.Returns(config);
        return monitor;
    }

    private static readonly TimeProvider FixedTime = TimeProvider.System;

    [Fact]
    public void TextLogFormatter_HasCorrectName()
    {
        Assert.Equal("niarru-text", TextLogFormatter.FormatterName);
    }

    [Fact]
    public void JsonLogFormatter_HasCorrectName()
    {
        Assert.Equal("niarru-json", JsonLogFormatter.FormatterName);
    }

    [Fact]
    public void TextLogFormatter_WritesMessage()
    {
        var formatter = new TextLogFormatter(CreateOptionsMonitor(), FixedTime);
        var writer = new StringWriter();

        var logEntry = new LogEntry<string>(
            LogLevel.Information, "TestCategory", new EventId(1), "Hello World",
            null, (s, _) => s);

        formatter.Write(logEntry, null, writer);

        var output = writer.ToString();
        Assert.Contains("[INFO]", output);
        Assert.Contains("[TestCategory]", output);
        Assert.Contains("Hello World", output);
    }

    [Fact]
    public void TextLogFormatter_WritesExceptionDetails()
    {
        var formatter = new TextLogFormatter(CreateOptionsMonitor(), FixedTime);
        var writer = new StringWriter();
        var exception = new InvalidOperationException("test error");

        var logEntry = new LogEntry<string>(
            LogLevel.Error, "TestCategory", new EventId(1), "Error occurred",
            exception, (s, _) => s);

        formatter.Write(logEntry, null, writer);

        var output = writer.ToString();
        Assert.Contains("Error occurred", output);
        Assert.Contains("InvalidOperationException", output);
        Assert.Contains("test error", output);
    }

    [Fact]
    public void TextLogFormatter_SkipsEmptyMessage()
    {
        var formatter = new TextLogFormatter(CreateOptionsMonitor(), FixedTime);
        var writer = new StringWriter();

        var logEntry = new LogEntry<string>(
            LogLevel.Information, "TestCategory", new EventId(1), "",
            null, (s, _) => s);

        formatter.Write(logEntry, null, writer);
        Assert.Empty(writer.ToString());
    }

    [Fact]
    public void JsonLogFormatter_WritesValidJson()
    {
        var formatter = new JsonLogFormatter(CreateOptionsMonitor(), FixedTime);
        var writer = new StringWriter();

        var logEntry = new LogEntry<string>(
            LogLevel.Warning, "TestCategory", new EventId(1), "Warning message",
            null, (s, _) => s);

        formatter.Write(logEntry, null, writer);

        var output = writer.ToString().Trim();
        Assert.StartsWith("{", output);
        Assert.EndsWith("}", output);
        Assert.Contains("\"severity\":\"WARN\"", output);
        Assert.Contains("\"message\":\"Warning message\"", output);
        Assert.Contains("\"loggerName\":\"TestCategory\"", output);
    }

    [Fact]
    public void JsonLogFormatter_IncludesExceptionObject()
    {
        var formatter = new JsonLogFormatter(CreateOptionsMonitor(), FixedTime);
        var writer = new StringWriter();
        var exception = new InvalidOperationException("boom");

        var logEntry = new LogEntry<string>(
            LogLevel.Error, "TestCategory", new EventId(1), "Error",
            exception, (s, _) => s);

        formatter.Write(logEntry, null, writer);

        var output = writer.ToString();
        Assert.Contains("\"exception\"", output);
        Assert.Contains("InvalidOperationException", output);
    }

    [Theory]
    [InlineData(42, true)]
    [InlineData("hello", true)]
    [InlineData(null, true)]
    public void TryGetSerializableValue_HandlesCommonTypes(object? value, bool expected)
    {
        var result = TextLogFormatter.TryGetSerializableValue(value, out var serializable);
        Assert.Equal(expected, result);
        if (expected && value != null)
            Assert.Equal(value, serializable);
    }

    [Fact]
    public void TryGetSerializableValue_RejectsType()
    {
        Assert.False(TextLogFormatter.TryGetSerializableValue(typeof(string), out _));
    }

    [Fact]
    public void TryGetSerializableValue_RejectsDelegate()
    {
        Func<int> func = () => 42;
        Assert.False(TextLogFormatter.TryGetSerializableValue(func, out _));
    }
}
