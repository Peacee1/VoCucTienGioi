using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Legacy repair tools remain available, but never run merely because a script reloads.
public static class MobileEditorMigrations
{
    static readonly SortedDictionary<string, Action> pending = new SortedDictionary<string, Action>();
    static bool running;
    public static void Register(Action action)
    {
        if (action == null) return;
        pending[action.Method.DeclaringType.FullName + "." + action.Method.Name + ".v1"] = action;
    }

    [MenuItem("Tu Tien Online/Mobile/Bảo trì UI/Chạy các bản sửa đang chờ")]
    public static void RunPending()
    {
        if (running || Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
            {
                Debug.LogWarning("Hãy lưu hoặc hoàn tác scene đang sửa trước khi chạy bảo trì UI.");
                return;
            }
        string project = Path.GetFullPath(".");
        string backup = Path.Combine(Path.GetTempPath(), "VoCucTienGioi-UIMigrations",
            DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
        // Copy first; a failed backup aborts maintenance before any changes.
        foreach (string folder in new[] { "Assets/Scenes/Mobile", "Assets/Resources/Mobile/UI" })
            if (Directory.Exists(folder))
                foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                    if (file.EndsWith(".unity") || file.EndsWith(".prefab") || file.EndsWith(".meta"))
                    {
                        string destination = Path.Combine(backup, file);
                        Directory.CreateDirectory(Path.GetDirectoryName(destination));
                        File.Copy(Path.GetFullPath(file), destination, false);
                    }
        var actions = new List<KeyValuePair<string, Action>>(pending);
        running = true;
        try
        {
            foreach (var item in actions)
            {
                item.Value();
                File.AppendAllText(Path.Combine(backup, "history.txt"),
                    DateTime.UtcNow.ToString("O") + " checked " + item.Key + Environment.NewLine);
            }
            Debug.Log("Đã kiểm tra các bản sửa UI đang chờ. Bản sao lưu: " + backup);
        }
        finally { running = false; }
    }
}
