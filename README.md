# streaik-messages

.NET contracts for the Anthropic Messages API. They cover requests, content blocks, tool calls and streaming events. [streaik-providers](https://github.com/Streaik/streaik-providers) uses the library in its provider integrations.

## Example request

```json
{
  "model": "claude-sonnet-4-6",
  "max_tokens": 64,
  "messages": [{ "role": "user", "content": "Say hi" }]
}
```
