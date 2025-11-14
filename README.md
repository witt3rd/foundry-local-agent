# Foundry Local Agent

A C# console application that supports switching between local Foundry models and OpenAI API.

## Prerequisites

- .NET 8.0 SDK
- For local usage: Foundry service running (`foundry service start`)
- For OpenAI usage: OpenAI API key

## Installation

```bash
cd FoundryLocalAgent
dotnet restore
dotnet build
```

## Usage

### Using Local Foundry (Default)

```bash
dotnet run
```

### Using OpenAI API

**PowerShell:**
```powershell
$env:USE_OPENAI="true"
$env:OPENAI_API_KEY="sk-your-api-key-here"
dotnet run
```

**Bash/WSL:**
```bash
USE_OPENAI=true OPENAI_API_KEY=sk-your-api-key-here dotnet run
```

## Features

### Tool Calling (Function Calling)

The application demonstrates OpenAI's tool calling feature by implementing a weather lookup function. The model can:

- Detect when it needs weather information
- Call the local `GetWeather` function with appropriate parameters
- Handle multiple tool calls in a single request
- Support optional parameters (temperature unit: celsius/fahrenheit)
- Generate natural language responses based on tool results

**Example interaction:**
```
User: "What's the weather like in Boston and Paris? Compare them."

Model: [Calls GetWeather("Boston") and GetWeather("Paris")]
Assistant: "In Boston, it's currently sunny with a temperature of 72°F,
while Paris is experiencing cloudy conditions at 18°C..."
```

The implementation shows:
- Tool definition using `ChatTool.CreateFunctionTool`
- JSON schema for function parameters
- Handling `ChatFinishReason.ToolCalls`
- Parsing tool arguments with `JsonDocument`
- Multi-turn conversation loop

## Configuration

The application uses environment variables for configuration:

| Variable | Description | Default |
|----------|-------------|---------|
| `USE_OPENAI` | Set to "true" to use OpenAI API | `false` (uses local Foundry) |
| `OPENAI_API_KEY` | Your OpenAI API key | Required when `USE_OPENAI=true` |
| `OPENAI_MODEL` | OpenAI model to use | `gpt-4o-mini` |
| `FOUNDRY_ENDPOINT` | Local Foundry endpoint URL | `http://127.0.0.1:49934/v1` |
| `FOUNDRY_MODEL` | Local model ID | `Phi-4-mini-instruct-generic-gpu:4` |

## Examples

### Use a different local model

```powershell
$env:FOUNDRY_MODEL="your-model-id:version"
dotnet run
```

### Use a different OpenAI model

```powershell
$env:USE_OPENAI="true"
$env:OPENAI_API_KEY="sk-your-key"
$env:OPENAI_MODEL="gpt-4"
dotnet run
```

### Use a different Foundry endpoint

```powershell
$env:FOUNDRY_ENDPOINT="http://localhost:8080/v1"
dotnet run
```

## Foundry Setup

### Models

```sh
> foundry cache ls
Models cached on device:
   Alias                                             Model ID
💾 phi-4-mini                                        Phi-4-mini-instruct-generic-gpu:4
```

### Finding Available Models

List available models from your Foundry service:

```bash
curl http://127.0.0.1:49934/v1/models
```

Or use the Foundry CLI:

```bash
foundry service ps
```

## Dependencies

- `OpenAI` (2.6.0) - Official OpenAI .NET client
- `Azure.AI.OpenAI` (2.1.0) - Azure OpenAI extensions
- `System.ClientModel` (1.7.0) - Client abstraction library
