using System.Text.Json;
using Xunit;

namespace Streaik.Messages.ContractTests;

public class NativeMetadataTests
{
    [Fact]
    public void AsyncToolHistoryPreservesRunningAndLateResults()
    {
        var request = JsonSerializer.Deserialize<MessagesRequest>("""
            {"model":"claude-opus-5-5","max_tokens":1024,"tools":[
              {"name":"lookup","input_schema":{"type":"object"}},
              {"type":"wait_20261101","name":"wait","max_wait_seconds":600}],"messages":[
              {"role":"user","content":"Look it up"},
              {"role":"assistant","content":[{"type":"tool_use","id":"toolu_lookup","name":"lookup","input":{}}]},
              {"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_lookup","status":"running","content":"Lookup is running."}]},
              {"role":"assistant","content":[{"type":"tool_use","id":"toolu_wait","name":"wait","input":{}}]},
              {"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_wait","content":"A result arrived."},
                {"type":"tool_result","tool_use_id":"toolu_lookup","status":"failed","content":"Lookup failed."}]}]}
            """, MessagesJson.Default)!;
        var wire = JsonSerializer.SerializeToElement(request, MessagesJson.Default);
        Assert.Equal(600, wire.GetProperty("tools")[1].GetProperty("max_wait_seconds").GetInt32());
        Assert.Equal("wait_20261101", wire.GetProperty("tools")[1].GetProperty("type").GetString());
        Assert.False(wire.GetProperty("tools")[0].TryGetProperty("async", out _));
        var history = wire.GetProperty("messages");
        Assert.Equal("running", history[2].GetProperty("content")[0].GetProperty("status").GetString());
        var results = history[4].GetProperty("content");
        Assert.False(results[0].TryGetProperty("status", out _));
        Assert.Equal("toolu_lookup", results[1].GetProperty("tool_use_id").GetString());
        Assert.Equal("failed", results[1].GetProperty("status").GetString());
        Assert.False(results[1].TryGetProperty("is_error", out _));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("false")]
    [InlineData("9007199254740993")]
    [InlineData("{\"nested\":[1,true,null]}")]
    public void MetadataAndRootExtensionsRemainSeparate(string value)
    {
        var json = JsonSerializer.Deserialize<JsonElement>("{\"model\":\"test\",\"messages\":[],\"max_tokens\":10,\"metadata\":{\"user_id\":\"user\"},\"future\":" + value + "}");
        var request = json.Deserialize<MessagesRequest>(MessagesJson.Default)!;
        Assert.Equal("user", request.Metadata!.UserId);
        Assert.True(JsonElement.DeepEquals(json.GetProperty("future"), request.AdditionalProperties!["future"]));
        var serialized = JsonSerializer.SerializeToElement(request, MessagesJson.Default);
        Assert.True(JsonElement.DeepEquals(json.GetProperty("future"), serialized.GetProperty("future")));
        Assert.True(JsonElement.DeepEquals(json.GetProperty("metadata"), serialized.GetProperty("metadata")));
        Assert.False(serialized.TryGetProperty("anthropic", out _));
    }
}
