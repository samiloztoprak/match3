using UnityEngine;

// Shows an interstitial after every few won levels. Replayed levels count too.
public static class InterstitialPolicy
{
    public const int WinsPerInterstitial = 5;
    private const string WinsKey = "ads.wins_since_interstitial";

    public static int WinCount => PlayerPrefs.GetInt(WinsKey, 0);

    public static bool IsDue => WinCount >= WinsPerInterstitial;

    public static void RegisterWin()
    {
        PlayerPrefs.SetInt(WinsKey, PlayerPrefs.GetInt(WinsKey, 0) + 1);
        PlayerPrefs.Save();
    }

    // Reset only after an ad was really shown, so a failed load does not skip the next one.
    public static void MarkShown()
    {
        PlayerPrefs.SetInt(WinsKey, 0);
        PlayerPrefs.Save();
    }
}
