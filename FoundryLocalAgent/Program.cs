using OpenAI;
using OpenAI.Chat;
using System.ClientModel;

// Configuration: Use environment variables or defaults
// Set USE_OPENAI=true to use OpenAI API, otherwise uses local Foundry
bool useOpenAI = Environment.GetEnvironmentVariable("USE_OPENAI")?.ToLower() == "true";

string apiKey;
string modelId;
OpenAIClientOptions? options = null;

if (useOpenAI)
{
    // OpenAI Configuration
    apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
        ?? throw new InvalidOperationException("OPENAI_API_KEY environment variable is required when USE_OPENAI=true");
    modelId = Environment.GetEnvironmentVariable("OPENAI_MODEL") ?? "gpt-4o-mini";
    Console.WriteLine($"Using OpenAI API with model: {modelId}");
}
else
{
    // Local Foundry Configuration
    string endpoint = Environment.GetEnvironmentVariable("FOUNDRY_ENDPOINT") ?? "http://127.0.0.1:49934/v1";
    apiKey = "not-needed"; // Local endpoint doesn't require a real API key
    modelId = Environment.GetEnvironmentVariable("FOUNDRY_MODEL") ?? "Phi-4-mini-instruct-generic-gpu:4";

    options = new OpenAIClientOptions
    {
        Endpoint = new Uri(endpoint)
    };
    Console.WriteLine($"Using local Foundry at {endpoint} with model: {modelId}");
}

// Create the OpenAI client
OpenAIClient client = options != null
    ? new OpenAIClient(new ApiKeyCredential(apiKey), options)
    : new OpenAIClient(new ApiKeyCredential(apiKey));

// Get a chat client for your model
ChatClient chatClient = client.GetChatClient(modelId);

// Create chat messages
List<ChatMessage> messages = new()
{
    new SystemChatMessage("You are a helpful assistant."),
    new UserChatMessage("What is the capital of France?"),
};

// Get chat completion
try
{
    ChatCompletion completion = chatClient.CompleteChat(messages);
    Console.WriteLine(completion.Content[0].Text);
}
catch (System.ClientModel.ClientResultException ex)
{
    Console.WriteLine($"Error: {ex.Message}");
    Console.WriteLine($"Status: {ex.Status}");
    if (ex.InnerException != null)
    {
        Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
    }
    // Try to get response content if available
    Console.WriteLine($"Full exception: {ex}");
}
