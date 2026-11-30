using System.Collections;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class Boot : MonoBehaviour
{
    private const string LoadingScreenKey = "LoadingScreen";

#if UNITY_EDITOR
    public const string PlayLevelKey = "Match3.PlayLevelDirect";
#endif
    
    // Geçici açılış ölçümü: her adımın uygulama başlangıcından itibaren süresini loglar.
    public static void LogTiming(string step)
    {
        Debug.Log($"[BootTiming] {step}: {Time.realtimeSinceStartup:F2}s");
    }

    private IEnumerator Start()
    {
        Application.targetFrameRate = 60;
        
        LogTiming("Boot.Start");
        yield return Addressables.InitializeAsync();
        LogTiming("Addressables initialized");

        AsyncOperationHandle<GameObject> handle = Addressables.LoadAssetAsync<GameObject>(LoadingScreenKey);
        yield return handle;
        LogTiming("LoadingScreen loaded");

        if (handle.Status != AsyncOperationStatus.Succeeded)
        {
            Debug.LogError($"[Boot] Could not load '{LoadingScreenKey}': {handle.OperationException}");
            yield break;
        }

        LoadingScreen.Register(handle.Result.GetComponent<LoadingScreen>());
#if UNITY_EDITOR
        if (UnityEditor.SessionState.GetBool(PlayLevelKey, false))
        {
            UnityEditor.SessionState.EraseBool(PlayLevelKey);
            SceneLoader.LoadGame();
            yield break;
        }
#endif
        yield return CollectionCatalogSource.Load();
        LogTiming("Collection catalog loaded");

        RemoteLevelSync sync = gameObject.AddComponent<RemoteLevelSync>();
        DontDestroyOnLoad(gameObject);
        StartCoroutine(sync.SyncLevels(() => Destroy(gameObject)));
        LogTiming("Menu load requested");
        SceneLoader.LoadMenu();
    }
}
