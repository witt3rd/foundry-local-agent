using System.ClientModel;
using System.Text.Json;
using OpenAI;
using OpenAI.Chat;

// Configuration: Use environment variables or defaults
// Set USE_OPENAI=true to use OpenAI API, otherwise uses local Foundry
bool useOpenAI = Environment.GetEnvironmentVariable("USE_OPENAI")?.ToLower() == "true";

string apiKey;
string modelId;
OpenAIClientOptions? options = null;

if (useOpenAI)
{
    // OpenAI Configuration
    apiKey =
        Environment.GetEnvironmentVariable("OPENAI_API_KEY")
        ?? throw new InvalidOperationException(
            "OPENAI_API_KEY environment variable is required when USE_OPENAI=true"
        );
    modelId = Environment.GetEnvironmentVariable("OPENAI_MODEL") ?? "gpt-4o-mini";
    Console.WriteLine($"Using OpenAI API with model: {modelId}");
}
else
{
    // Local Foundry Configuration
    string endpoint =
        Environment.GetEnvironmentVariable("FOUNDRY_ENDPOINT") ?? "http://127.0.0.1:49934/v1";
    apiKey = "not-needed"; // Local endpoint doesn't require a real API key
    modelId =
        Environment.GetEnvironmentVariable("FOUNDRY_MODEL") ?? "Phi-4-mini-instruct-generic-gpu:4";

    options = new OpenAIClientOptions { Endpoint = new Uri(endpoint) };
    Console.WriteLine($"Using local Foundry at {endpoint} with model: {modelId}");
}

// Create the OpenAI client
OpenAIClient client =
    options != null
        ? new OpenAIClient(new ApiKeyCredential(apiKey), options)
        : new OpenAIClient(new ApiKeyCredential(apiKey));

// Get a chat client for your model
ChatClient chatClient = client.GetChatClient(modelId);

// Define the weather tool
ChatTool getWeatherTool = ChatTool.CreateFunctionTool(
    functionName: nameof(GetWeather),
    functionDescription: "Get the current weather in a given location",
    functionParameters: BinaryData.FromBytes(
        """
        {
          "type": "object",
          "properties": {
            "location": {
              "type": "string",
              "description": "The city and state, e.g. Boston, MA"
            },
            "unit": {
              "type": "string",
              "enum": ["celsius", "fahrenheit"],
              "description": "The temperature unit to use. Defaults to fahrenheit."
            }
          },
          "required": ["location"]
        }
        """u8.ToArray()
    )
);

// Create chat messages
List<ChatMessage> messages = new()
{
    new SystemChatMessage(
        "You are a helpful assistant. Use the get_weather tool to answer questions about the weather."
    ),
    new UserChatMessage("What's the weather like in Boston and Paris? Compare them."),
};

// Create chat completion options with tools
ChatCompletionOptions completionOptions = new() { Tools = { getWeatherTool } };

// Tool calling loop
try
{
    bool requiresAction;
    do
    {
        requiresAction = false;
        ChatCompletion completion = chatClient.CompleteChat(messages, completionOptions);

        switch (completion.FinishReason)
        {
            case ChatFinishReason.Stop:
                // Normal completion - show the response
                messages.Add(new AssistantChatMessage(completion));
                Console.WriteLine($"\nAssistant: {completion.Content[0].Text}");
                break;

            case ChatFinishReason.ToolCalls:
                // Model wants to call tools
                Console.WriteLine($"\n[Model requested {completion.ToolCalls.Count} tool call(s)]");
                messages.Add(new AssistantChatMessage(completion));

                foreach (ChatToolCall toolCall in completion.ToolCalls)
                {
                    Console.WriteLine($"  Tool: {toolCall.FunctionName}");
                    Console.WriteLine($"  Arguments: {toolCall.FunctionArguments}");

                    switch (toolCall.FunctionName)
                    {
                        case nameof(GetWeather):
                            // Parse the tool arguments
                            using (
                                JsonDocument argsJson = JsonDocument.Parse(
                                    toolCall.FunctionArguments
                                )
                            )
                            {
                                string location =
                                    argsJson.RootElement.GetProperty("location").GetString()
                                    ?? throw new InvalidOperationException("Location is required");

                                string unit = argsJson.RootElement.TryGetProperty(
                                    "unit",
                                    out JsonElement unitElement
                                )
                                    ? unitElement.GetString() ?? "fahrenheit"
                                    : "fahrenheit";

                                // Call the local function
                                string weatherResult = GetWeather(location, unit);
                                Console.WriteLine($"  Result: {weatherResult}");

                                // Add the tool result to messages
                                messages.Add(new ToolChatMessage(toolCall.Id, weatherResult));
                            }
                            break;

                        default:
                            throw new NotImplementedException(
                                $"Tool {toolCall.FunctionName} is not implemented"
                            );
                    }
                }

                // Continue the loop to get the final response
                requiresAction = true;
                break;

            case ChatFinishReason.Length:
                Console.WriteLine("\n[Response truncated due to length]");
                break;

            case ChatFinishReason.ContentFilter:
                Console.WriteLine("\n[Response filtered due to content policy]");
                break;

            default:
                Console.WriteLine($"\n[Unknown finish reason: {completion.FinishReason}]");
                break;
        }
    } while (requiresAction);
}
catch (System.ClientModel.ClientResultException ex)
{
    Console.WriteLine($"\nError: {ex.Message}");
    Console.WriteLine($"Status: {ex.Status}");
    if (ex.InnerException != null)
    {
        Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
    }
}

// Local weather function (simulated)
static string GetWeather(string location, string unit = "fahrenheit")
{
    // Simulate weather data - in a real app, you'd call a weather API
    var weather = new Dictionary<string, (double temp, string condition)>
    {
        ["boston"] = (72, "Sunny"),
        ["boston, ma"] = (72, "Sunny"),
        ["paris"] = (18, "Cloudy"),
        ["paris, france"] = (18, "Cloudy"),
        ["new york"] = (68, "Rainy"),
        ["new york, ny"] = (68, "Rainy"),
        ["london"] = (15, "Foggy"),
        ["london, uk"] = (15, "Foggy"),
    };

    string key = location.ToLower();
    if (weather.TryGetValue(key, out var data))
    {
        double temp = data.temp;
        string condition = data.condition;

        // Convert to celsius if requested
        if (unit.ToLower() == "celsius")
        {
            temp = (temp - 32) * 5 / 9;
            return $"The weather in {location} is {condition} with a temperature of {temp:F1}°C";
        }

        return $"The weather in {location} is {condition} with a temperature of {temp:F0}°F";
    }

    return $"Weather data for {location} is not available. (This is a simulated response)";
}
