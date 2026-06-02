using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using AiTools.Core;
using Newtonsoft.Json;
using UnityEngine;

namespace AiTools.Providers
{
    [CreateAssetMenu(fileName = "AnthropicConfig", menuName = "AI Tools/Providers/Anthropic")]
    public class AnthropicConfig : LlmProviderConfig
    {
        [Tooltip("Your Anthropic API key")]
        public string apiKey;

        [Tooltip("Model to use")]
        public string model = "claude-sonnet-4-20250514";

        [Tooltip("Max tokens in the response")]
        public int maxTokens = 1024;

        public override ILlmProvider CreateProvider() => new AnthropicProvider(this);
    }

    public class AnthropicProvider : ILlmProvider
    {
        private static readonly HttpClient _client = new HttpClient();
        private readonly AnthropicConfig _config;

        private const string BaseUrl = "https://api.anthropic.com/v1/messages";
        private const string ApiVersion = "2023-06-01";

        public AnthropicProvider(AnthropicConfig config)
        {
            _config = config;
        }

        public async Task<string> Complete(string prompt, List<Object> context = null)
        {
            var body = new
            {
                model = _config.model,
                max_tokens = _config.maxTokens,
                messages = new[] { new { role = "user", content = prompt } }
            };

            var request = new HttpRequestMessage(HttpMethod.Post, BaseUrl)
            {
                Content = new StringContent(
                    JsonConvert.SerializeObject(body),
                    Encoding.UTF8,
                    "application/json"
                )
            };

            request.Headers.Add("x-api-key", _config.apiKey);
            request.Headers.Add("anthropic-version", ApiVersion);

            var response = await _client.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Debug.LogError($"[Anthropic] Error: {json}");
                return null;
            }

            var parsed = JsonConvert.DeserializeObject<AnthropicResponse>(json);
            return parsed?.content?[0]?.text;
        }

        private class AnthropicResponse
        {
            public List<ContentBlock> content { get; set; }
        }

        private class ContentBlock
        {
            public string type { get; set; }
            public string text { get; set; }
        }
    }
}
