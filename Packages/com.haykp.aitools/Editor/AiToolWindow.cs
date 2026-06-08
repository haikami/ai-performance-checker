using System.Collections.Generic;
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

        protected readonly List<Object> _assets = new();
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
            
            DrawToolbar();
            GUILayout.Space(10);
            DrawDropArea();
            GUILayout.Space(10);
            DrawAssetList();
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

        protected void Send()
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
        private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal();
        

        if (GUILayout.Button("Clear"))
        {
            _assets.Clear();
        }

        EditorGUILayout.EndHorizontal();
    }

    private void DrawDropArea()
    {
        Rect dropArea = GUILayoutUtility.GetRect(
            0,
            80,
            GUILayout.ExpandWidth(true));

        GUI.Box(dropArea, "Drag & Drop Files or Folders Here");

        Event evt = Event.current;

        switch (evt.type)
        {
            case EventType.DragUpdated:
            case EventType.DragPerform:
            {
                if (!dropArea.Contains(evt.mousePosition))
                    return;

                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;

                if (evt.type == EventType.DragPerform)
                {
                    DragAndDrop.AcceptDrag();
                    AddAssets(DragAndDrop.objectReferences);
                }

                evt.Use();
                break;
            }
        }
    }

    private void DrawAssetList()
    {
        EditorGUILayout.LabelField(
            $"Assets ({_assets.Count})",
            EditorStyles.boldLabel);

        GUILayout.Space(5);

        for (int i = 0; i < _assets.Count; i++)
        {
            Object asset = _assets[i];

            if (asset == null)
                continue;

            EditorGUILayout.BeginHorizontal();

            Texture icon = AssetDatabase.GetCachedIcon(
                AssetDatabase.GetAssetPath(asset));

            GUILayout.Label(
                icon,
                GUILayout.Width(18),
                GUILayout.Height(18));

            EditorGUILayout.LabelField(asset.name);

            if (GUILayout.Button("X", GUILayout.Width(25)))
            {
                _assets.RemoveAt(i);
                i--;
            }

            EditorGUILayout.EndHorizontal();
        }
    }

    private void AddAssets(Object[] objectsToAdd)
    {
        foreach (Object obj in objectsToAdd)
        {
            if (obj == null)
                continue;

            if (!_assets.Contains(obj))
            {
                _assets.Add(obj);
            }
        }

        Repaint();
    }
    }
}

/*
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class AssetListWindow : EditorWindow
{
    private readonly List<Object> assets = new();

    [MenuItem("Tools/Asset List Window")]
    private static void ShowWindow()
    {
        GetWindow<AssetListWindow>("Asset List");
    }

    private void OnGUI()
    {
        DrawToolbar();

        GUILayout.Space(10);

        DrawDropArea();

        GUILayout.Space(10);

        DrawAssetList();
    }

}
 */