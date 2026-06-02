using System.Threading.Tasks;
using AiTools.Core;
using UnityEditor;
using UnityEngine;

namespace AiTools.Editor
{
    public abstract class AiToolWindow : EditorWindow
    {
        [SerializeField]
        private LlmProviderConfig _providerConfig;

        private ILlmProvider _provider;
        private bool _isWaiting;
        private string _lastError;

        // ── Implement in each tool ────────────────────────────────────────────

        /// <summary>Draw your tool-specific controls above the Send button.</summary>
        protected abstract void DrawToolUI();

        /// <summary>Build the full prompt to send to the LLM.</summary>
        protected abstract string BuildPrompt();

        /// <summary>Handle the LLM response.</summary>
        protected abstract void OnResponseReceived(string response);

        /// <summary>Label shown on the Send button.</summary>
        protected virtual string SendButtonLabel => "Analyse";

        // ── EditorWindow lifecycle ────────────────────────────────────────────

        private void OnGUI()
        {
            DrawProviderConfig();
            EditorGUILayout.Space();
            DrawToolUI();
            EditorGUILayout.Space();
            DrawSendButton();
            DrawError();
        }

        // ── Private drawing ───────────────────────────────────────────────────

        private void DrawProviderConfig()
        {
            EditorGUI.BeginChangeCheck();
            _providerConfig = (LlmProviderConfig)EditorGUILayout.ObjectField(
                "LLM Provider",
                _providerConfig,
                typeof(LlmProviderConfig),
                false
            );
            if (EditorGUI.EndChangeCheck())
                _provider = null; // reset so it gets recreated on next send
        }

        private void DrawSendButton()
        {
            EditorGUI.BeginDisabledGroup(_isWaiting || _providerConfig == null);

            var label = _providerConfig == null
                ? "Assign a provider config first"
                : _isWaiting ? "Waiting..." : SendButtonLabel;

            if (GUILayout.Button(label))
                Send();

            EditorGUI.EndDisabledGroup();
        }

        private void DrawError()
        {
            if (string.IsNullOrEmpty(_lastError)) return;
            EditorGUILayout.HelpBox(_lastError, MessageType.Error);
        }

        private void Send()
        {
            _lastError = null;
            _isWaiting = true;
            _provider ??= _providerConfig.CreateProvider();

            var prompt = BuildPrompt();

            _ = _provider.Complete(prompt).ContinueWith(t =>
            {
                _isWaiting = false;

                if (t.IsFaulted)
                {
                    _lastError = t.Exception?.GetBaseException().Message;
                    Repaint();
                    return;
                }

                if (t.Result == null)
                {
                    _lastError = "No response received. Check the console for details.";
                    Repaint();
                    return;
                }

                OnResponseReceived(t.Result);
                Repaint();

            }, TaskScheduler.FromCurrentSynchronizationContext());
        }
    }
}
