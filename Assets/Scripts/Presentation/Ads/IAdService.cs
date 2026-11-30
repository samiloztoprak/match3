using System;

// Game code talks to ads only through this interface, so the ad network can change without touching gameplay code.
public interface IAdService
{
    void Initialize();

    // Calls onFinished with true when an ad was shown and closed, false when no ad could be shown.
    void ShowInterstitial(Action<bool> onFinished);

    // True where the consent SDK requires an in-app way to change consent (EEA, UK, Switzerland).
    bool PrivacyOptionsRequired { get; }

    void ShowPrivacyOptions();
}

// Used until a real service is installed, and in places where ads should never appear.
public sealed class NullAdService : IAdService
{
    public void Initialize() { }

    public void ShowInterstitial(Action<bool> onFinished) => onFinished?.Invoke(false);

    public bool PrivacyOptionsRequired => false;

    public void ShowPrivacyOptions() { }
}

public static class Ads
{
    public static IAdService Service { get; private set; } = new NullAdService();

    public static void Install(IAdService service)
    {
        Service = service ?? new NullAdService();
        Service.Initialize();
    }
}
