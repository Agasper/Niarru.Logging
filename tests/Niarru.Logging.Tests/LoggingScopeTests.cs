namespace Niarru.Logging.Tests;

public class LoggingScopeTests
{
    [Fact]
    public void Empty_ReturnsNewEmptyScope()
    {
        var scope = LoggingScope.Empty;
        Assert.Empty(scope);
    }

    [Fact]
    public void Empty_ReturnsDifferentInstances()
    {
        var a = LoggingScope.Empty;
        var b = LoggingScope.Empty;
        Assert.NotSame(a, b);
    }

    [Fact]
    public void AddMethod_SetsMethodKey()
    {
        var scope = new LoggingScope().AddMethod("/Test/Method");
        Assert.Equal("/Test/Method", scope["Method"]);
    }

    [Fact]
    public void AddDuration_SetsDurationMsKey()
    {
        var scope = new LoggingScope().AddDuration(123);
        Assert.Equal(123L, scope["DurationMs"]);
    }

    [Fact]
    public void AddPeer_SetsPeerKey()
    {
        var scope = new LoggingScope().AddPeer("127.0.0.1");
        Assert.Equal("127.0.0.1", scope["Peer"]);
    }

    [Fact]
    public void AddExceptionId_SetsExceptionIdAsString()
    {
        var id = Guid.NewGuid();
        var scope = new LoggingScope().AddExceptionId(id);
        Assert.Equal(id.ToString(), scope["ExceptionId"]);
    }

    [Fact]
    public void AddConnectionId_SetsConnectionIdKey()
    {
        var scope = new LoggingScope().AddConnectionId("conn-1");
        Assert.Equal("conn-1", scope["ConnectionId"]);
    }

    [Fact]
    public void AddUserId_SetsUserIdKey()
    {
        var scope = new LoggingScope().AddUserId("user-42");
        Assert.Equal("user-42", scope["UserId"]);
    }

    [Fact]
    public void AddStatusCode_SetsStatusCodeKey()
    {
        var scope = new LoggingScope().AddStatusCode("OK");
        Assert.Equal("OK", scope["StatusCode"]);
    }

    [Fact]
    public void AddCustom_SetsArbitraryKey()
    {
        var scope = new LoggingScope().AddCustom("RoomId", "room-1");
        Assert.Equal("room-1", scope["RoomId"]);
    }

    [Fact]
    public void AddCustom_ThrowsOnNullKey()
    {
        Assert.Throws<ArgumentException>(() => new LoggingScope().AddCustom(null!, "value"));
    }

    [Fact]
    public void Chaining_ReturnsSameInstance()
    {
        var scope = new LoggingScope();
        var result = scope.AddMethod("m").AddDuration(1).AddPeer("p");
        Assert.Same(scope, result);
    }

    [Fact]
    public void MergeFrom_AddsNewKeys()
    {
        var a = new LoggingScope().AddMethod("m");
        var b = new LoggingScope().AddPeer("p");
        a.MergeFrom(b);

        Assert.Equal("m", a["Method"]);
        Assert.Equal("p", a["Peer"]);
    }

    [Fact]
    public void MergeFrom_DoesNotOverwriteByDefault()
    {
        var a = new LoggingScope().AddMethod("a");
        var b = new LoggingScope().AddMethod("b");
        a.MergeFrom(b);

        Assert.Equal("a", a["Method"]);
    }

    [Fact]
    public void MergeFrom_OverwritesWhenRequested()
    {
        var a = new LoggingScope().AddMethod("a");
        var b = new LoggingScope().AddMethod("b");
        a.MergeFrom(b, overwrite: true);

        Assert.Equal("b", a["Method"]);
    }

    [Fact]
    public void ContainsKey_ReturnsTrueForExistingKey()
    {
        var scope = new LoggingScope().AddMethod("m");
        Assert.True(scope.ContainsKey("Method"));
    }

    [Fact]
    public void ContainsKey_ReturnsFalseForMissingKey()
    {
        var scope = new LoggingScope();
        Assert.False(scope.ContainsKey("Method"));
    }

    [Fact]
    public void TryGetValue_ReturnsTrueAndValueForExistingKey()
    {
        var scope = new LoggingScope().AddMethod("m");
        Assert.True(scope.TryGetValue("Method", out var value));
        Assert.Equal("m", value);
    }

    [Fact]
    public void Enumeration_ReturnsAllPairs()
    {
        var scope = new LoggingScope().AddMethod("m").AddDuration(1);
        var dict = scope.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        Assert.Equal(2, dict.Count);
        Assert.Equal("m", dict["Method"]);
        Assert.Equal(1L, dict["DurationMs"]);
    }

    [Fact]
    public void ToString_EmptyScope_ReturnsEmpty()
    {
        Assert.Equal("LoggingScope { Empty }", new LoggingScope().ToString());
    }

    [Fact]
    public void ToString_WithValues_ContainsKeyValuePairs()
    {
        var scope = new LoggingScope().AddMethod("test");
        var str = scope.ToString();
        Assert.Contains("Method=test", str);
    }
}
