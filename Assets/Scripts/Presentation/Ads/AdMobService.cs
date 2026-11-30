using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

public sealed class AdMobService : IAdService
{
    private InterstitialAd _interstitial;
    private bool _sdkStarted;
    private bool _loading;

    public bool IsReady => _interstitial != null && _interstitial.CanShowAd();

    public bool PrivacyOptionsRequired =>
        ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

    public void Initialize()
    {
        MobileAds.RaiseAdEventsOnUnityMainThread = true;
        // Creates the dispatcher that runs callbacks on the main thread. Consent callbacks arrive before the SDK starts it.
        MobileAdsEventExecutor.Initialize();
        Log($"Initialize. Consent status: {ConsentInformation.ConsentStatus}, can request ads: {ConsentInformation.CanRequestAds()}");

        // Consent from an earlier session is enough to start right away.
        if (ConsentInformation.CanRequestAds())
        {
            StartSdk();
        }

        // Ask for consent (GDPR) first. The form only appears where it is required.
        // Consent callbacks can arrive on an Android thread, so every one is moved to the Unity main thread.
        ConsentInformation.Update(CreateConsentRequest(), updateError => OnMainThread(() =>
        {
            if (updateError != null)
            {
                LogWarning($"Consent update failed: {updateError.Message}");
                if (ConsentInformation.CanRequestAds()) StartSdk();
                return;
            }

            Log($"Consent updated. Status: {ConsentInformation.ConsentStatus}");
            ConsentForm.LoadAndShowConsentFormIfRequired(formError => OnMainThread(() =>
            {
                if (formError != null)
                {
                    LogWarning($"Consent form failed: {formError.Message}");
                }

                bool canRequestAds = ConsentInformation.CanRequestAds();
                Log($"Consent finished. Status: {ConsentInformation.ConsentStatus}, can request ads: {canRequestAds}, privacy options: {ConsentInformation.PrivacyOptionsRequirementStatus}");
                if (canRequestAds) StartSdk();
            }));
        }));
    }

    public void ShowInterstitial(Action<bool> onFinished)
    {
        if (!IsReady)
        {
            Log($"Interstitial not ready (SDK started: {_sdkStarted}, loading: {_loading}). Skipping.");
            LoadInterstitial();
            onFinished?.Invoke(false);
            return;
        }

        InterstitialAd ad = _interstitial;
        _interstitial = null;
        bool finished = false;

        void Finish(bool shown)
        {
            if (finished) return;
            finished = true;
            ad.Destroy();
            LoadInterstitial();
            onFinished?.Invoke(shown);
        }

        ad.OnAdFullScreenContentClosed += () =>
        {
            Log("Interstitial closed.");
            Finish(true);
        };
        ad.OnAdFullScreenContentFailed += error =>
        {
            LogWarning($"Interstitial failed to show: {error.GetMessage()}");
            Finish(false);
        };

        Log("Showing interstitial.");
        ad.Show();
    }

    public void ShowPrivacyOptions()
    {
        Log("Showing privacy options.");
        ConsentForm.ShowPrivacyOptionsForm(error => OnMainThread(() =>
        {
            if (error != null)
            {
                LogWarning($"Privacy options failed: {error.Message}");
            }
            Log($"Privacy options closed. Status: {ConsentInformation.ConsentStatus}");
            if (ConsentInformation.CanRequestAds()) StartSdk();
        }));
    }

    private void StartSdk()
    {
        if (_sdkStarted) return;
        _sdkStarted = true;

        Log("Starting Mobile Ads SDK.");
        MobileAds.Initialize(_ => OnMainThread(() =>
        {
            Log("Mobile Ads SDK started.");
            LoadInterstitial();
        }));
    }

    private void LoadInterstitial()
    {
        if (!_sdkStarted || _loading || _interstitial != null) return;
        _loading = true;

        string adUnitId = AdKeys.AndroidInterstitialId;
        Log($"Loading interstitial ({(Debug.isDebugBuild ? "test" : "live")} ad unit).");
        InterstitialAd.Load(adUnitId, new AdRequest(), (ad, error) =>
        {
            _loading = false;
            if (error != null || ad == null)
            {
                // No retry loop here: the next ShowInterstitial call tries to load again.
                LogWarning($"Interstitial failed to load: {error}");
                return;
            }

            _interstitial = ad;
            Log("Interstitial loaded.");
        });
    }

    private static ConsentRequestParameters CreateConsentRequest()
    {
        var request = new ConsentRequestParameters();
        string testDevice = AdKeys.TestDeviceHashedId;
        if (Debug.isDebugBuild && !string.IsNullOrEmpty(testDevice))
        {
            // Development builds only: the test phone acts as if it were in the EEA.
            request.ConsentDebugSettings = new ConsentDebugSettings
            {
                DebugGeography = DebugGeography.EEA,
                TestDeviceHashedIds = new List<string> { testDevice }
            };
            Log("Consent debug: EEA geography for the test device.");
        }
        return request;
    }

    private static void OnMainThread(Action action) => MobileAdsEventExecutor.ExecuteInUpdate(action);

    private static void Log(string message) => Debug.Log($"[Ads] {message}");

    private static void LogWarning(string message) => Debug.LogWarning($"[Ads] {message}");
}
