using Bhaptics.SDK2;
using UnityEngine;

public sealed class VestHapticsStartup : MonoBehaviour
{
    [SerializeField] private GameObject sdkPrefab;

    private void Awake()
    {
        if (FindFirstObjectByType<BhapticsSDK2>() != null)
            return;

        if (sdkPrefab == null)
        {
            Debug.LogWarning("bHaptics: SDK prefab is not assigned.");
            return;
        }

        var settings = BhapticsSettings.Instance;

        if (settings == null ||
            string.IsNullOrWhiteSpace(settings.AppId) ||
            string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            Debug.LogWarning("bHaptics: Application is not linked.");
            return;
        }

        Instantiate(sdkPrefab);

        Debug.Log("bHaptics: SDK prefab instantiated.");
    }
}