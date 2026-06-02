using AiTools.Editor;
using AiTools.Editor.Helpers;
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

            GUIStyle style = new GUIStyle(EditorStyles.wordWrappedLabel);

            float width = EditorGUIUtility.currentViewWidth - 40;
            float height = style.CalcHeight(new GUIContent(_response), width);

            _scroll = EditorGUILayout.BeginScrollView(
                _scroll,
                false,
                true,
                GUILayout.Height(300));

            EditorGUILayout.SelectableLabel(
                _response,
                style,
                GUILayout.Height(height));

            EditorGUILayout.EndScrollView();
        }

        protected override string BuildPrompt() => AssetContextBuilder.BuildPrompt(_prompt, _assets);

        protected override void OnResponseReceived(string response) => _response = response;
    }
}
