using System.Text.Json;
using Streaik.Messages;
using Xunit;

namespace Streaik.Messages.ContractTests;

public sealed class ResumptionContractTests
{
    [Fact]
    public void Optional_options_and_incomplete_content_round_trip_without_changing_legacy_json()
    {
        var request = new MessagesRequest { Model = "fixture", MaxTokens = 24, Messages = [] };
        Assert.False(JsonSerializer.SerializeToElement(request, MessagesJson.Default).TryGetProperty("resumption", out _));
        request.Resumption = new() { Type = "enabled" };
        Assert.False(JsonSerializer.SerializeToElement(request, MessagesJson.Default).GetProperty("resumption").TryGetProperty("token", out _));
        var parsed = JsonSerializer.Deserialize<MessagesResponse>("""
            {"content":[{"type":"thinking","thinking":"","signature":"opaque"},{"type":"redacted_thinking","data":"opaque-redacted"}],
             "incomplete_content":[{"type":"incomplete_tool_use","future":null}],"stop_reason":"server_timeout",
             "stop_details":{"type":"server_timeout","resumption":{"type":"available","token":"opaque-token","future":false}}}
            """, MessagesJson.Default)!;
        Assert.Equal("opaque-token", parsed.StopDetails!.Resumption!.Token);
        Assert.Equal(2, parsed.Content.Count);
        Assert.Equal("opaque", parsed.Content[0].Signature);
        Assert.Equal("opaque-redacted", parsed.Content[1].Data);
        var wire = JsonSerializer.SerializeToElement(parsed, MessagesJson.Default);
        Assert.Equal(JsonValueKind.Null, wire.GetProperty("incomplete_content")[0].GetProperty("future").ValueKind);
        Assert.False(wire.GetProperty("stop_details").GetProperty("resumption").GetProperty("future").GetBoolean());
    }

    [Theory]
    [InlineData("null", null)]
    [InlineData("0", 0)]
    [InlineData("150", 150)]
    public void Thinking_estimates_and_resume_markers_preserve_native_stream_fields(string value, int? count)
    {
        var frame = JsonSerializer.Deserialize<MessageStreamPart>($$"""
            {"type":"content_block_delta","index":0,"replayed":false,"delta":{"type":"thinking_delta","thinking":"","estimated_tokens":{{value}} } }
            """, MessagesJson.Default)!;
        Assert.Equal(count, frame.Delta!.EstimatedTokens);
        Assert.False(JsonSerializer.SerializeToElement(frame, MessagesJson.Default).GetProperty("replayed").GetBoolean());
        Assert.Equal(value, JsonSerializer.SerializeToElement(frame, MessagesJson.Default).GetProperty("delta").GetProperty("estimated_tokens").GetRawText());
        var closed = JsonSerializer.Deserialize<MessageStreamPart>("""{"type":"content_block_stop","index":0,"incomplete":true}""", MessagesJson.Default)!;
        Assert.True(closed.Incomplete);
        var legacy = new MessageStreamDelta { Type = "thinking_delta", Thinking = "" };
        Assert.False(JsonSerializer.SerializeToElement(legacy, MessagesJson.Default).TryGetProperty("estimated_tokens", out _));
    }
}
