using AiTools.Editor;
using AiTools.Editor.Helpers;
using UnityEditor;
using UnityEngine;

namespace AiTools.Tools
{
    /// <summary>
    /// AI-powered performance analysis tool.
    /// Arms a ProfilerRecorder session, waits for Play Mode to stop or pause,
    /// then sends the captured frame data + asset context to the LLM.
    /// </summary>
    public class PerformanceProfilerWindow : AiToolWindow
    {
        // ── State machine ─────────────────────────────────────────────────────

        private enum RecordingState { Idle, Armed, Analyzing }

        private RecordingState _state = RecordingState.Idle;

        // ── Profiler ──────────────────────────────────────────────────────────

        private ProfilerDataCollector _collector;

        [SerializeField] private int _frameCapacity = 300;
        [SerializeField] private bool _customMarkers;
        [SerializeField] private string _customMarkersText = string.Join("\n", ProfilerDataCollector.DefaultMarkers);

        // ── Response ──────────────────────────────────────────────────────────

        private string _response = "";
        private string _additionalContext = "";
        private Vector2 _responseScroll;

        // ── Menu ──────────────────────────────────────────────────────────────

        [MenuItem("AI Tools/Performance Profiler")]
        public static void Open() => GetWindow<PerformanceProfilerWindow>("Performance Profiler");

        // ── AiToolWindow overrides ────────────────────────────────────────────

        protected override string SendButtonLabel => "Analyse";

        protected override void DrawToolUI()
        {
            DrawStateIndicator();
            EditorGUILayout.Space(6);
            DrawRecordButton();
            EditorGUILayout.Space(6);
            DrawSettings();
            EditorGUILayout.Space(6);
            DrawAdditionalContext();
            EditorGUILayout.Space(6);
            DrawResponse();
        }

        protected override string BuildPrompt()
        {
            string frameTable = _collector?.BuildFrameTable(_frameCapacity)
                                ?? "[No profiler data available]";

            string userContext = string.IsNullOrWhiteSpace(_additionalContext)
                ? ""
                : $"\n\nADDITIONAL CONTEXT FROM DEVELOPER:\n{_additionalContext}";

            string assetContext = AssetContextBuilder.BuildPrompt("", _assets);

            return
                $"You are a Unity performance expert. Analyse the profiler data below and identify:\n" +
                $"1. Frame time hotspots and spikes\n" +
                $"2. GC allocation pressure (frequency and size)\n" +
                $"3. Rendering cost patterns\n" +
                $"4. Correlate findings with the provided scripts where possible\n" +
                $"5. Suggest concrete, prioritised fixes\n" +
                $"\nPROFILER DATA ({_frameCapacity} frame rolling window):\n" +
                $"```\n{frameTable}\n```" +
                userContext +
                (string.IsNullOrEmpty(assetContext) ? "" : $"\n\nSCRIPT CONTEXT:\n{assetContext}");
        }

        protected override void OnResponseReceived(string response)
        {
            _response = response;
            _state = RecordingState.Idle; // analysis done, back to idle
        }

        // ── Lifecycle ─────────────────────────────────────────────────────────

        private void OnEnable()
        {
            // Safety: if Unity reloads domain while armed, clean up
            // if (_state == RecordingState.Armed)
            //     Disarm();
            if (_state == RecordingState.Armed && _collector == null)
                Arm();
        }

        // private void OnDisable() => Disarm();

        // ── Drawing ───────────────────────────────────────────────────────────

        private void DrawStateIndicator()
        {
            Color originalBg = GUI.backgroundColor;

            (string label, Color color) = _state switch
            {
                RecordingState.Idle      => ("● Idle — ready to record", new Color(0.5f, 0.5f, 0.5f)),
                RecordingState.Armed     => ("⏺ Armed — waiting for Play Mode to stop or pause...", new Color(1f, 0.35f, 0.35f)),
                RecordingState.Analyzing => ("⏳ Analyzing — sending data to LLM...", new Color(1f, 0.75f, 0.2f)),
                _                        => ("", Color.white)
            };

            GUI.backgroundColor = color;
            EditorGUILayout.HelpBox(label, MessageType.None);
            GUI.backgroundColor = originalBg;
        }

        private void DrawRecordButton()
        {
            EditorGUI.BeginDisabledGroup(_state == RecordingState.Analyzing);

            if (_state == RecordingState.Idle)
            {
                if (GUILayout.Button("⏺  Record for Performance", GUILayout.Height(32)))
                    Arm();
            }
            else if (_state == RecordingState.Armed)
            {
                Color originalBg = GUI.backgroundColor;
                GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);

                if (GUILayout.Button("⏹  Stop & Analyze Now", GUILayout.Height(32)))
                    TriggerAnalysis();

                GUI.backgroundColor = originalBg;
            }
            else
            {
                GUILayout.Button("⏳  Analyzing...", GUILayout.Height(32));
            }

            EditorGUI.EndDisabledGroup();
        }

        private void DrawSettings()
        {
            _customMarkers = EditorGUILayout.Foldout(_customMarkers, "Profiler Settings", true);
            if (!_customMarkers) return;

            EditorGUI.indentLevel++;
            _frameCapacity = EditorGUILayout.IntSlider("Frame Capacity", _frameCapacity, 60, 600);
            EditorGUILayout.LabelField("Markers (one per line)", EditorStyles.miniLabel);
            _customMarkersText = EditorGUILayout.TextArea(_customMarkersText, GUILayout.MinHeight(60));
            EditorGUI.indentLevel--;
        }

        private void DrawAdditionalContext()
        {
            EditorGUILayout.LabelField("Additional Context (optional)", EditorStyles.boldLabel);
            _additionalContext = EditorGUILayout.TextArea(
                _additionalContext,
                GUILayout.MinHeight(50));
        }

        private void DrawResponse()
        {
            if (string.IsNullOrEmpty(_response)) return;

            EditorGUILayout.LabelField("Analysis", EditorStyles.boldLabel);

            GUIStyle style = new GUIStyle(EditorStyles.wordWrappedLabel);
            float width = EditorGUIUtility.currentViewWidth - 40;
            float height = Mathf.Max(200, style.CalcHeight(new GUIContent(_response), width));

            _responseScroll = EditorGUILayout.BeginScrollView(
                _responseScroll,
                GUILayout.Height(Mathf.Min(height, 400)));

            EditorGUILayout.SelectableLabel(_response, style, GUILayout.Height(height));

            EditorGUILayout.EndScrollView();
        }

        // ── State transitions ─────────────────────────────────────────────────

        private void Arm()
        {
            string[] markers = _customMarkersText
                .Split('\n', System.StringSplitOptions.RemoveEmptyEntries);

            _collector?.Dispose();
            _collector = new ProfilerDataCollector(markers, _frameCapacity);
            _state = RecordingState.Armed;
            _response = "";

            if (!EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = true;
            }
            
            EditorApplication.pauseStateChanged  += OnPauseStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private void Disarm()
        {
            EditorApplication.pauseStateChanged   -= OnPauseStateChanged;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;

            _collector?.Dispose();
            _collector = null;

            if (_state == RecordingState.Armed)
                _state = RecordingState.Idle;

            Repaint();
        }

        // ── Play Mode event handlers ──────────────────────────────────────────

        private void OnPauseStateChanged(PauseState pauseState)
        {
            if (_state != RecordingState.Armed) return;
            if (pauseState == PauseState.Paused)
                TriggerAnalysis();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (_state != RecordingState.Armed) return;

            // ExitingPlayMode: Play Mode is ending, data still accessible
            if (change == PlayModeStateChange.ExitingPlayMode)
                TriggerAnalysis();
        }

        private void TriggerAnalysis()
        {
            // Unsubscribe immediately so we don't double-fire
            EditorApplication.pauseStateChanged   -= OnPauseStateChanged;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;

            _state = RecordingState.Analyzing;
            Repaint();

            // Defer Send() by one frame so the editor state settles
            // (ExitingPlayMode fires mid-transition; direct Send() can throw)
            EditorApplication.delayCall += () =>
            {
                Send();

                // Dispose collector after data has been read in BuildPrompt()
                // We do it after Send() so BuildPrompt() can still access it
                _collector?.Dispose();
                _collector = null;
            };
        }
    }
}
