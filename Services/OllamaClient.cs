using System.Drawing.Imaging;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using YUK1.Constants;
using YUK1.Models;

namespace YUK1.Services;

public class OllamaClient : DisposableServiceBase, IOllamaClient
{
    private const int HealthCheckTimeoutSeconds = 3;
    private const int MaxContextMessages = 10;
    private const string SystemPrompt = "You are Y.U.K.1, a lightweight system assistant on Windows 11. Give short answers in under 3 sentences. Only use tools when the user asks to check system specs, open an app, or switch between Light/Dark mode.";

    private readonly IConfigurationService _configService;
    private readonly HttpClient _httpClient;
    private static readonly object[] _toolDefinitions = BuildToolDefinitions();

    public OllamaClient(IConfigurationService configService)
    {
        _configService = configService;
        _httpClient = new HttpClient();

        _httpClient.BaseAddress = new Uri(_configService.Settings.Ollama.BaseUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(_configService.Settings.Ollama.TimeoutSeconds);
    }

    public async Task<bool> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(HealthCheckTimeoutSeconds));

            using var response = await _httpClient.GetAsync(AppConstants.OllamaEndPoint.Tags, timeoutCts.Token);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException) { return false; }
        catch (OperationCanceledException) { return false; }
    }

    public async Task<AiReply> SendChatAsync(IReadOnlyList<ChatMessage> history, CancellationToken cancellationToken = default)
    {
        var ollamaCfg = _configService.Settings.Ollama;

        var messages = new List<object>
        {
            new { role = "system", content = SystemPrompt }
        };

        int startIndex = Math.Max(0, history.Count - MaxContextMessages); // Only check 10 latest messages
        string lastRole = "system";
        for (int i = startIndex; i < history.Count; i++)
        {
            var message = history[i];
            if (message.Role != ChatRole.User && message.Role != ChatRole.Assistant) continue;

            string currentRole = message.Role == ChatRole.User ? "user" : "assistant";
            var payloadItem = new { role = currentRole, content = message.Content };

            if (currentRole == "user" && lastRole == "user")
                messages[messages.Count - 1] = payloadItem;
            else
            {
                messages.Add(payloadItem);
                lastRole = currentRole;
            }
        }

        var ollamaFields = new
        {

            model = ollamaCfg.ModelName,
            messages,
            tools = _toolDefinitions,
            stream = false,
            keep_alive = ollamaCfg.KeepAlive
        };

        try
        {
            string json = JsonSerializer.Serialize(ollamaFields);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(AppConstants.OllamaEndPoint.Chat, content, cancellationToken
            );
            if (!response.IsSuccessStatusCode) return new AiReply { Text = "Ollama return connection error!", IsError = true };

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            return ParseChatResponse(responseJson);
        }
        catch
        {
            return new AiReply { Text = "Cannot connect with Ollama at localhost:11434!", IsError = true };
        }
    }

    protected override void ReleaseResources()
    {
        _httpClient.Dispose();
    }

    private static AiReply ParseChatResponse(string responseJson)
    {
        using var doc = JsonDocument.Parse(responseJson);
        if (!doc.RootElement.TryGetProperty("message", out var message))
            return new AiReply { Text = "Invalid Ollama response!", IsError = true };

        string content = string.Empty;
        if (message.TryGetProperty("content", out var contentProp))
            content = contentProp.GetString() ?? string.Empty;

        if (message.TryGetProperty("tool_calls", out var calls) && calls.ValueKind == JsonValueKind.Array && calls.GetArrayLength() > 0)
        {
            var func = calls[0].GetProperty("function");
            string toolName = func.GetProperty("name").GetString() ?? string.Empty;
            string? arg = func.TryGetProperty("arguments", out var args) && args.TryGetProperty("app_name", out var app) ? app.GetString() : null;

            if (!string.IsNullOrWhiteSpace(toolName))
            {
                return new AiReply
                {
                    PendingTool = new ToolCallRequest
                    {
                        ToolName = toolName,
                        Argument = arg
                    },
                    Text = string.IsNullOrWhiteSpace(content) ? $"Requesting tool: {toolName}" : content
                };
            }
        }
        if (string.IsNullOrWhiteSpace(content)) content = "I don't have a tool for that action yet. Please try again later!";
        return new AiReply { Text = content.Trim() };
    }

    private static object[] BuildToolDefinitions()
    {
        var openAppFunc = new
        {
            type = "function",
            function = new
            {
                name = AppConstants.Tools.OpenApp,
                description = "Open a safe whitelisted destop application by name (e.g. notepad, calc, paint, explorer, taskmgr)",
                parameters = new
                {
                    type = "object",
                    properties = new { app_name = new { type = "string" } },
                    required = new[] { "app_name" }
                }
            },
        };

        var getSummeryFunc = new
        {
            type = "function",
            function = new
            {
                name = AppConstants.Tools.GetSummary,
                description = "Summary all monitor system (e.g. CPU, RAM, GPU, Storge)",
                parameters = new
                {
                    type = "object",
                    properties = new { }
                }
            },
        };

        var toggleDarkModeFunc = new
        {
            type = "function",
            function = new
            {
                name = AppConstants.Tools.ToggleDarkMode,
                description = "Switch to light/dark theme mode",
                parameters = new
                {
                    type = "object",
                    properties = new { }
                }
            }
        };

        return new object[] { getSummeryFunc, openAppFunc, toggleDarkModeFunc };
    }
}
