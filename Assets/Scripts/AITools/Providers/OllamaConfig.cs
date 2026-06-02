using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using AiTools.Core;
using Newtonsoft.Json;
using UnityEngine;

namespace AiTools.Providers
{
    [CreateAssetMenu(fileName = "OllamaConfig", menuName = "AI Tools/Providers/Ollama")]
    public class OllamaConfig : LlmProviderConfig
    {
        [Tooltip("Ollama base URL. Default: http://localhost:11434")]
        public string baseUrl = "http://localhost:11434";

        [Tooltip("Model name as it appears in 'ollama list'")]
        public string model = "llama3.1";

        public override ILlmProvider CreateProvider() => new OllamaProvider(this);
    }

    public class OllamaProvider : ILlmProvider
    {
        private static readonly HttpClient _client = new HttpClient();
        private readonly OllamaConfig _config;

        public OllamaProvider(OllamaConfig config)
        {
            _config = config;
        }

        public async Task<string> Complete(string prompt, List<Object> context = null)
        {
            var body = new
            {
                model = _config.model,
                prompt = prompt,
                stream = false
            };

            var content = new StringContent(
                JsonConvert.SerializeObject(body),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _client.PostAsync($"{_config.baseUrl}/api/generate", content);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Debug.LogError($"[Ollama] Error: {json}");
                return null;
            }

            return JsonConvert.DeserializeObject<OllamaResponse>(json)?.response;
        }

        private class OllamaResponse
        {
            public string response { get; set; }
        }
    }
}
