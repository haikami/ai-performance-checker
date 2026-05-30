using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Newtonsoft.Json;


public class ApiCaller : MonoBehaviour
{
    public static async Task<string> CallAnthropic(string prompt)
    {
        var client = new HttpClient();
    
        var body = new
        {
            model = "claude-sonnet-4-20250514",
            max_tokens = 1024,
            messages = new[] { new { role = "user", content = prompt } }
        };

        var content = new StringContent(
            JsonConvert.SerializeObject(body),
            Encoding.UTF8,
            "application/json"
        );

        client.DefaultRequestHeaders.Add("x-api-key", "YOUR_KEY");
        client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

        var response = await client.PostAsync("https://api.anthropic.com/v1/messages", content);
        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            Debug.LogError($"Anthropic error: {json}");
            return null;
        }

        var parsed = JsonConvert.DeserializeObject<AnthropicResponse>(json);
        return parsed.content[0].text;
    }
    
    public static async Task<string> CallOllama(string prompt)
    {
        var client = new HttpClient();

        var body = new
        {
            model = "llama3.1",
            prompt = prompt,
            stream = false
        };

        var content = new StringContent(
            JsonConvert.SerializeObject(body),
            Encoding.UTF8,
            "application/json"
        );

        var result = await client.PostAsync("http://localhost:11434/api/generate", content);
        var json = await result.Content.ReadAsStringAsync();

        if (!result.IsSuccessStatusCode)
        {
            Debug.LogError($"Ollama error: {json}");
            return null;
        }
        
        return JsonConvert.DeserializeObject<OllamaResponse>(json)?.response;
    }
}

[Serializable]
public class OllamaResponse
{
    public string response;
}

// Response shape
[Serializable]
public class AnthropicResponse
{
    public List<ContentBlock> content;
}

[Serializable]
public class ContentBlock
{
    public string type;
    public string text;
}
