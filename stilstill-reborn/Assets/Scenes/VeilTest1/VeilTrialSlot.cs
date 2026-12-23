#if UNITY_EDITOR
using UnityEngine;
using MistAndEcho.Narrative;
using MistAndEcho.UI;
using UnityEngine.InputSystem;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// Only the experimental scene has this component. Keep the chapter's normal slot intact.
[DefaultExecutionOrder(-5000)]
public sealed class VeilTrialSlot : MonoBehaviour
{
    ChapterOneController chapter;
    string ownedSlot;

    void Awake()
    {
        chapter = GetComponent<ChapterOneController>();
        if (string.IsNullOrEmpty(CheckpointSaveProbe.TestSavePath))
        {
            ownedSlot = System.IO.Path.Combine(Application.persistentDataPath, "veil-test-1.json");
            CheckpointSaveProbe.TestSavePath = ownedSlot;
        }
    }

    void Update()
    {
        // F9 normally uses LoadScene(name), which cannot open a scene outside Build Settings.
        var keys = Keyboard.current;
        if (keys == null || !keys.f9Key.wasPressedThisFrame || chapter.IsNoteOpen || chapter.IsNotebookOpen ||
            keys.f5Key.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame || keys.iKey.wasPressedThisFrame ||
            gameObject.scene.buildIndex >= 0) return;
        chapter.enabled = false;
        EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path, new LoadSceneParameters(LoadSceneMode.Single));
    }

    void OnDestroy()
    {
        if (ownedSlot != null && CheckpointSaveProbe.TestSavePath == ownedSlot)
            CheckpointSaveProbe.TestSavePath = null;
    }
}
#endif
