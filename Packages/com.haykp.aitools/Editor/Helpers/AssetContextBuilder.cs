using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace AiTools.Editor.Helpers
{
    public static class AssetContextBuilder
    {
        private const int MaxFileChars = 10000;

        public static string BuildPrompt(string prompt, List<Object> assets)
        {
            var contextText = BuildContext(assets);
            return string.IsNullOrEmpty(contextText)
                ? prompt
                : $"{contextText}\n\n{prompt}";
        }

        private static string BuildContext(List<Object> assets)
        {
            if (assets == null || assets.Count == 0)
                return string.Empty;

            var sb = new StringBuilder();

            sb.AppendLine("=== PROJECT CONTEXT ===");

            foreach (var asset in assets)
            {
                if (asset == null)
                    continue;

                string path = AssetDatabase.GetAssetPath(asset);

                if (AssetDatabase.IsValidFolder(path))
                {
                    AppendFolder(sb, path);
                }
                else
                {
                    AppendFile(sb, path);
                }
            }

            sb.AppendLine("=== END PROJECT CONTEXT ===");

            return sb.ToString();
        }

        private static void AppendFolder(StringBuilder sb, string folderPath)
        {
            sb.AppendLine();
            sb.AppendLine($"[FOLDER] {folderPath}");

            string[] guids = AssetDatabase.FindAssets("", new[] { folderPath });

            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);

                if (assetPath == folderPath)
                    continue;

                sb.AppendLine($"  {assetPath}");
            }
        }

        private static void AppendFile(StringBuilder sb, string assetPath)
        {
            sb.AppendLine();
            sb.AppendLine($"[FILE] {assetPath}");

            string extension = Path.GetExtension(assetPath).ToLowerInvariant();

            // Text-based assets
            if (extension is ".cs" or ".shader" or ".cginc" or ".hlsl"
                or ".json" or ".txt" or ".xml" or ".yaml"
                or ".uss" or ".uxml")
            {
                string absolutePath = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    assetPath);

                if (File.Exists(absolutePath))
                {
                    string content = File.ReadAllText(absolutePath);

                    if (content.Length > MaxFileChars)
                        content = content.Substring(0, MaxFileChars);

                    sb.AppendLine("```");
                    sb.AppendLine(content);
                    sb.AppendLine("```");
                }
            }
        }
    }
}