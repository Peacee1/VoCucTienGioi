using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MobileBackgroundMusic : MonoBehaviour
{
    private const string ClipPath = "Mobile/Audio/TieuDaoDu-HuntBGM";
    private static MobileBackgroundMusic instance;
    private AudioListener loadingListener;

    internal static void EnsurePlaying()
    {
        if (instance) return;

        var clip = GameResources.Load<AudioClip>(ClipPath);
        if (!clip) return;

        var root = new GameObject("Mobile Background Music");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<MobileBackgroundMusic>();

        var source = root.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0;
        source.clip = clip;
        MobileGameMenus.ApplyAudioPreferences(source, music: true);

        instance.loadingListener = root.AddComponent<AudioListener>();
        instance.UpdateListener(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        SceneManager.sceneLoaded += instance.UpdateListener;
        source.Play();
    }

    private void UpdateListener(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            loadingListener.enabled = scene.name == "LichLuyenLoading";
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= UpdateListener;
        if (instance == this) instance = null;
    }
}
