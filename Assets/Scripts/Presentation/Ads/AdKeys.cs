using UnityEngine;

// Real ad unit IDs live in AdKeys.Local.cs, which is git-ignored. Copy AdKeys.Local.cs.example to create it.
// Without that file the project still compiles and uses Google's test ad unit.
public static partial class AdKeys
{
    // Google's public test ad unit for Android interstitials.
    private const string TestAndroidInterstitialId = "ca-app-pub-3940256099942544/1033173712";

    public static string AndroidInterstitialId
    {
        get
        {
            // Development builds and the editor always use test ads, so our own ads are never clicked by mistake.
            if (Debug.isDebugBuild) return TestAndroidInterstitialId;

            string id = null;
            GetLocalAndroidInterstitialId(ref id);
            if (string.IsNullOrEmpty(id))
            {
                Debug.LogWarning("[Ads] AdKeys.Local.cs has no interstitial ID. Using the test ad unit.");
                return TestAndroidInterstitialId;
            }
            return id;
        }
    }

    static partial void GetLocalAndroidInterstitialId(ref string id);

    // Hashed ID of a test phone, printed by UserMessagingPlatform in logcat. Development builds on that phone
    // act as if they were in the EEA, so the consent form and the privacy options button can be tested.
    public static string TestDeviceHashedId
    {
        get
        {
            string id = null;
            GetLocalTestDeviceHashedId(ref id);
            return id;
        }
    }

    static partial void GetLocalTestDeviceHashedId(ref string id);
}
