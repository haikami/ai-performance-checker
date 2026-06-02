using AiTools.Editor;
using UnityEditor;
using UnityEngine;

namespace AiTools.Tools
{
    /// <summary>
    /// Example tool — extend AiToolWindow to build any AI-powered editor tool.
    /// Delete this file once you have real tools.
    /// </summary>
    public class PromptTestWindow : AiToolWindow
    {
        private string _prompt = "";
        private string _response = "";
        private Vector2 _scroll;

        [MenuItem("AI Tools/Prompt Test")]
        public static void Open() => GetWindow<PromptTestWindow>("Prompt Test");

        protected override string SendButtonLabel => "Send";

        protected override void DrawToolUI()
        {
            EditorGUILayout.LabelField("Prompt", EditorStyles.boldLabel);
            _prompt = EditorGUILayout.TextArea(_prompt, GUILayout.MinHeight(80));

            if (!string.IsNullOrEmpty(_response))
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Response", EditorStyles.boldLabel);
                _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.MinHeight(120));
                EditorGUILayout.SelectableLabel(_response, EditorStyles.wordWrappedLabel, GUILayout.ExpandHeight(true));
                EditorGUILayout.EndScrollView();
            }
        }

        protected override string BuildPrompt() => _prompt;

        protected override void OnResponseReceived(string response) => _response = response;
    }
}
