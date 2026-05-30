using System;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public class CallAPIWindow : EditorWindow
{
    
    private string _prompt = "";
    private bool _isWaiting = false;
    
    [MenuItem("Tools/Test")]
    public static void OpenWindow()
    {
        GetWindow<CallAPIWindow>("Call API");
    }
    
    private void OnGUI()
    {
        _prompt = EditorGUILayout.TextField("Prompt", _prompt);

        EditorGUI.BeginDisabledGroup(_isWaiting);
        if (GUILayout.Button(_isWaiting ? "Waiting..." : "Send"))
        {
            _isWaiting = true;
            _ = ApiCaller.CallOllama(_prompt).ContinueWith(t =>
            {
                Debug.Log(t.Result);
                _isWaiting = false;
                Repaint();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }
        EditorGUI.EndDisabledGroup();
    }
}
