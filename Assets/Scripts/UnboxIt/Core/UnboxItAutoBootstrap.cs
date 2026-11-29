using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnboxIt
{
    /// <summary>
    /// Tự động khởi tạo UNBOX IT! ngay khi người dùng nhấn Play trong SampleScene hoặc UnboxIt_Main mà không cần kéo thả thủ công.
    /// </summary>
    public static class UnboxItAutoBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoLaunchOnSceneLoad()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName != "SampleScene" && sceneName != "UnboxIt_Main") return;

            if (Object.FindAnyObjectByType<UnboxItGameManager>() != null) return;

            GameObject gmObj = new GameObject("UnboxItGameManager");
            gmObj.AddComponent<UnboxItGameManager>();
        }
    }
}
