<H1 align="center">Playwire Unity SDK</H1>

<p align="center">
    <a href="https://github.com/intergi/playwire-unity-package/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/intergi/playwire-unity-package?label=version"></a>
</p>

---

# Requirements

- Unity 6000.0.23f1+ (LTS)
- iOS 13.0+ and Xcode 26.0
- Android API 25+

# Installation

The `Playwire Unity SDK` can be installed with the Unity Package Manager (recommended) or by importing a `.unitypackage`. Both install the same plugin, and the native Playwire SDKs are added to your iOS and Android projects automatically when you build.

## Option 1: Unity Package Manager (recommended)

1. In the Unity Editor, open `Window > Package Manager` (under `Window > Package Management` in newer Unity versions).
2. Click `+ > Install package from git URL...` and enter:

   ```text
   https://github.com/intergi/playwire-unity-package.git#<version>
   ```

   Replace `<version>` with the release you want (see the [releases](https://github.com/intergi/playwire-unity-package/releases)). The version is required: without it Unity would try to install the default branch, which does not contain the package.

   Alternatively, add the dependency to your project's `Packages/manifest.json`:

   ```json
   {
     "dependencies": {
       "com.playwire.unity": "https://github.com/intergi/playwire-unity-package.git#<version>"
     }
   }
   ```

3. To update, change the version in the URL (or in `manifest.json`).

> **Note**: If your own scripts live in an [assembly definition](https://docs.unity3d.com/Manual/assembly-definition-files.html), add a reference to `Playwire.Runtime`. Scripts without an assembly definition need no change.

## Option 2: `.unitypackage`

1. Download `playwire-unity.unitypackage` from the [latest release](https://github.com/intergi/playwire-unity-package/releases/latest).
2. Open the Unity Editor, go to `Assets > Import Package > Custom Package`.
3. In the Import Unity Package window, keep all the files selected, then click `Import`.

The files are imported into `Assets/Playwire`. To update, import the newer `.unitypackage` over the existing one.

## Native dependencies

When you build, the plugin adds the native SDKs to the generated projects:

- **Android**: `com.intergi.playwire:playwiresdk_total` and the Maven repositories it needs are added to the exported Gradle project.
- **iOS**: the [`playwire-ios-spm`](https://github.com/intergi/playwire-ios-spm) Swift package is added to the exported Xcode project and resolved by Xcode. Open `Unity-iPhone.xcodeproj` (not a workspace), and make sure Xcode can reach GitHub the first time it resolves packages.

Nothing needs to be resolved or installed manually.

# Configuration

Open `Edit > Project Settings > Playwire` and enter your Google Ad Manager app IDs (Android and iOS). These identifiers are emailed by your Playwire Account Manager.

This step is mandatory: builds fail with an error message when the app ID of the platform you are building is empty.

The same page lets you control the iOS App Tracking Transparency description. The settings are stored in `ProjectSettings/PlaywireSettings.asset`, so they are saved with your project and you can commit the file.

During the build, the plugin also adjusts the generated projects for you: Android permissions, features and metadata, the iOS `Info.plist` (Google app ID, tracking description, SKAdNetwork identifiers) and linker flags.

# Usage

## CMP

To comply with the [General Data Protection Regulation (GDPR) of the Interactive Advertising Bureau (iab)](https://www.iab.com/topics/privacy/gdpr), the Playwire Unity SDK uses Google UMP as a consent management platform (CMP). Google UMP is a IAB-compliant CMP, certified under the TCF framework.

If you want to use your own CMP and avoid colliding with the Playwire Unity SDK's CMP, it has to be compatible with TCF.

If you will not use our default Google UMP as a CMP, you must declare this before initializing the Playwire Unity SDK.
You can select between:

- `GoogleUmp`: This is the default and does not have to be declared.
- `AlreadyLaunched`: Indicates that you are using a third-party CMP, and that it has been initialized. You must launch your CMP and wait for the user response before you initialize our SDK.
- `None`: No CMP will be used. (This will dramatically affect your revenue!).

> **Note**: If you do not plan to use Google UMP, please contact your Account Coordinator as we may need to apply extra settings to your account so ad delivery can perform as expected.

```csharp
PlaywireSDK.CMP = PlaywireSDKBase.CMP.GoogleUMP;
// PlaywireSDK.CMP = PlaywireSDKBase.CMP.AlreadyLaunched;
// PlaywireSDK.CMP = PlaywireSDKBase.CMP.None;

PlaywireSDK.InitializeSDK("YOUR_PUBLISHER_ID", "YOUR_AN_APP_ID");
```

## Initialization

Initialize the Playwire Unity SDK in your app’s [`Start()`](https://docs.unity3d.com/ScriptReference/MonoBehaviour.Start.html) method.

```csharp
string publisherId = "YOUR_PUBLISHER_ID";
string appId;

#if UNITY_ANDROID
    appId = "YOUR_ANDROID_APP_ID"
#elif UNITY_IOS
    appId = "YOUR_IOS_APP_ID"
#else
    Debug.LogWarning("Unsupported platform.");
    return;
#endif

PlaywireSDK.InitializeSDK(publisherId, appId);
```

> **Note**: A configuration file metadata such as `YOUR_PUBLISHER_ID` and `YOUR_APP_ID` must be provided by your Playwire Account Manager.

When done, you will receive the `PlaywireSDKCallback.OnSDKInitializedEvent`.

> **Note**: If you call any method without initialization, the SDK notifies you about it in the IDE logs window.

### Firebase Initialization

If Firebase is integrated to the project, you must initialize the Playwire Unity SDK once you resolve all Firebase dependencies. See the [Firebase guide](https://firebase.google.com/docs/unity/setup) to complete the integration properly.

```csharp
using Firebase;

Firebase.FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task => {
    var dependencyStatus = task.Result;
    if (dependencyStatus == Firebase.DependencyStatus.Available) {
        string publisherId = "YOUR_PUBLISHER_ID";
        string appId;

        #if UNITY_ANDROID
            appId = "YOUR_ANDROID_APP_ID"
        #elif UNITY_IOS
            appId = "YOUR_IOS_APP_ID"
        #else
            Debug.LogWarning("Unsupported platform.");
            return;
        #endif

        PlaywireSDK.InitializeSDK(publisherId, appId);
    }
});
```

## Request for ads

## Test ads

To avoid ad filling issues during development, you may enable the 'test mode' to receive test ad creatives. It should be enabled before any ads requests, e.g. before SDK initialization. For banners, interstitials and app open ads, test mode will show a blue ad. For video ads, i.e - rewarded, test mode will show an actual video instead of a blue ad.

```csharp
PlaywireSDK.Test = true;
```

> **Note**: The test mode must be enabled only for development builds. Make sure you disabled it for production builds, otherwise it may impact on revenue.

### Request banner ads

To display a banner ad on your app, you must first request for the ad. Provide the ad unit and where it should be positioned.

> **Note**: If your Unity project is implemented on both iOS and Android platforms, the banner is placed in the same position, but you must use different ad units for each platform. See `UNITY_IOS` and `UNITY_ANDROID` [platform #define directives](https://docs.unity3d.com/Manual/PlatformDependentCompilation.html) as a possible solution.

```csharp
string BannerAdUnitId = "Banner";
PlaywireSDK.LoadBanner(BannerAdUnitId, PlaywireSDKBase.AdPosition.BottomCenter);
```

See table with available banner positions below.

| PlaywireSDKBase.AdPosition     | Description                                                 |
| ------------------------------ | ----------------------------------------------------------- |
| TopLeft                        | The banner is placed at the top left of the screen.      |
| TopCenter                      | The banner is placed at the top center of the screen.    |
| TopRight                       | The banner is placed at the top right of the screen.     |
| CenterLeft                     | The banner is placed at the center left of the screen.   |
| Center                         | The banner is placed at the center of the screen.        |
| CenterRight                    | The banner is placed at the center right of the screen.  |
| BottomLeft                     | The banner is placed at the bottom left of the screen.   |
| BottomCenter                   | The banner is placed at the bottom center of the screen. |
| BottomRight                    | The banner is placed at the bottom right of the screen.  |

If the banner is loaded successfully, you would receive `PlaywireSDKCallback.Banner.OnLoadedEvent`. If not, you would receive `PlaywireSDKCallback.Banner.OnFailedToLoadEvent`.

In case the banner is ready to be displayed, you can show it on the screen at the position you passed during loading or hide it.

```csharp
string BannerAdUnitId = "Banner";

PlaywireSDK.ShowBanner(BannerAdUnitId);

PlaywireSDK.HideBanner(BannerAdUnitId);
```

In case the banner should be deallocated, you have to destroy it, e.g., in your app's [`OnDestroy()`](https://docs.unity3d.com/ScriptReference/MonoBehaviour.OnDestroy.html) method.

```csharp
string BannerAdUnitId = "Banner";

PlaywireSDK.DestroyBanner(BannerAdUnitId);
```

In case the banner should be refreshed and the refresh data is available in the config file for this banner, you are able to refresh an ad content.

```csharp
string BannerAdUnitId = "Banner";

PlaywireSDK.RefreshBanner(BannerAdUnitId);
```

`PlaywireSDKCallback.Banner` provides the banner-related callbacks to inform you of the banner ad lifecycle. You can subscribe to be notified about events and how to handle them.

```csharp
void OnEnable () 
{
    // ...
    PlaywireSDKCallback.Banner.OnLoadedEvent += OnBannerLoadedEvent;
    PlaywireSDKCallback.Banner.OnFailedToLoadEvent += OnBannerFailedToLoadEvent;
    // ...
}

void OnBannerLoadedEvent(PlaywireSDKEventArgs args) 
{
    // ...
    PlaywireSDK.ShowBanner(args.AdUnitId);
    // ...
}

void OnBannerFailedToLoadEvent(PlaywireSDKErrorEventArgs args)
{
    // ...
}
```

See the list below for banner-related callbacks.

```csharp
... PlaywireSDKCallback {
    ... Banner {
        /// It is fired when the banner ad successfully loaded content.
        public static event Action<PlaywireSDKEventArgs> OnLoadedEvent

        /// It is fired when the banner ad failed to load content.
        public static event Action<PlaywireSDKErrorEventArgs> OnFailedToLoadEvent

        /// It is fired when the banner ad presented content.
        public static event Action<PlaywireSDKEventArgs> OnOpenedEvent

        /// It is fired when the banner ad dismissed content.
        public static event Action<PlaywireSDKEventArgs> OnClosedEvent

        /// It is fired when a click has been recorded for the banner ad.
        public static event Action<PlaywireSDKEventArgs> OnClickedEvent

        /// It is fired when an impression has been recorded for the banner ad.
        public static event Action<PlaywireSDKEventArgs> OnRecordedImpressionEvent
    }
}
```

### Request for interstitial ads

To display an interstitial ad on your app, you must first request it and provide the ad unit.

When requesting  an interstitial ad, we recommend that you do so in advance before planning to present it to your user as the loading process may take time.

```csharp
string InterstitialAdUnitId = "Interstitial";
PlaywireSDK.LoadInterstitial(InterstitialAdUnitId);
```

> **Note**: An interstitial ad is a one-time-use object, which means it must be loaded again after its shown. Use the `PlaywireSDK.IsInterstitialReady(string adUnitId)` method to check if the ad is ready to be presented.

If the interstitial is loaded successfully, you would receive `PlaywireSDKCallback.Interstitial.OnLoadedEvent`. If not, you would receive `PlaywireSDKCallback.Interstitial.OnFailedToLoadEvent`.
In case the interstitial is ready to be displayed, you can present full screen content.

```csharp
string InterstitialAdUnitId = "Interstitial";
PlaywireSDK.ShowInterstitial(InterstitialAdUnitId);
```

> **Note**: The interstitial ad is presented only if it is loaded and not shown previously. Otherwise, `PlaywireSDKCallback.Interstitial.OnFailedToOpenEvent` is invoked.

`PlaywireSDKCallback.Interstitial` provides interstitial-related callbacks to inform you about an interstitial ad lifecycle. You can subscribe to be notified about events and how to handle them.

```csharp
void OnEnable () 
{
    // ...
    PlaywireSDKCallback.Interstitial.OnLoadedEvent += OnInterstitialLoadedEvent;
    PlaywireSDKCallback.Interstitial.OnFailedToLoadEvent += OnInterstitialFailedToLoadEvent;
    // ...
}

void OnInterstitialLoadedEvent(PlaywireSDKEventArgs args) 
{
    // ...
    bool isInterstitialReady = PlaywireSDK.IsInterstitialReady(args.AdUnitId);

    if (!isInterstitialReady) {
        // Load interstitial again or show error.
        return;
    }
    PlaywireSDK.ShowInterstitial(args.AdUnitId);
    // ...
}

void OnInterstitialFailedToLoadEvent(PlaywireSDKErrorEventArgs args)
{
    // ...
}
```

See the list below for interstitial-related callbacks.

```csharp
... PlaywireSDKCallback {
    ... Interstitial {
        /// It is fired when the interstitial ad successfully loaded full screen content and ready to be presented.
        public static event Action<PlaywireSDKEventArgs> OnLoadedEvent

        /// It is fired when the interstitial ad failed to load full screen content.
        public static event Action<PlaywireSDKErrorEventArgs> OnFailedToLoadEvent

        /// It is fired when the interstitial ad presented full screen content.
        public static event Action<PlaywireSDKEventArgs> OnOpenedEvent

        /// It is fired when the interstitial ad failed to present full screen content.
        public static event Action<PlaywireSDKErrorEventArgs> OnFailedToOpenEvent

        /// It is fired when an interstitial ad dismissed full screen content and the user goes back to the application screen.
        public static event Action<PlaywireSDKEventArgs> OnClosedEvent

        /// It is fired when an impression has been recorded for the interstitial ad.
        public static event Action<PlaywireSDKEventArgs> OnRecordedImpressionEvent

        /// It is fired when a click has been recorded for the interstitial ad.
        public static event Action<PlaywireSDKEventArgs> OnClickedEvent
    }
}
```

### Request for rewarded ads

To display a rewarded ad on your app, you must first request it and provide the ad unit.

When requesting a rewarded ad, we recommend that you do so in advance before planning to present it to your user as the loading process may take time.

```csharp
string RewardedAdUnitId = "Rewarded";
PlaywireSDK.LoadRewarded(RewardedAdUnitId);
```

> **Note**: A rewarded ad is a one-time-use object, which means it must be loaded again after its shown. Use the `PlaywireSDK.IsRewardedReady(string adUnitId)` method to check if the ad is ready to be presented.

If the rewarded ad is loaded successfully, you would receive `PlaywireSDKCallback.Rewarded.OnLoadedEvent`. If not, you would receive `PlaywireSDKCallback.Rewarded.OnFailedToLoadEvent`.
In case the rewarded is ready to be displayed, you can present full screen content.

```csharp
string RewardedAdUnitId = "Rewarded";
PlaywireSDK.ShowRewarded(RewardedAdUnitId);
```

> **Note**: The rewarded ad is presented only if it is loaded and not shown previously. Otherwise `PlaywireSDKCallback.Rewarded.OnFailedToOpenEvent` is invoked.

`PlaywireSDKCallback.Rewarded` provides rewarded-related callbacks to inform you about a rewarded ad lifecycle. You can subscribe to be notified about the events and how to handle them.

```csharp
void OnEnable () 
{
    // ...
    PlaywireSDKCallback.Rewarded.OnLoadedEvent += OnRewardedLoadedEvent;
    PlaywireSDKCallback.Rewarded.OnFailedToLoadEvent += OnRewardedFailedToLoadEvent;
    PlaywireSDKCallback.Rewarded.OnEarnedEvent += OnRewardEarnedEvent;
    // ...
}

void OnRewardedLoadedEvent(PlaywireSDKEventArgs args) 
{
    // ...
    bool isRewardedReady = PlaywireSDK.IsRewardedReady(args.AdUnitId);

    if (!isRewardedReady) {
        // Load the rewarded again or show error.
        return;
    }
    PlaywireSDK.ShowRewarded(args.AdUnitId);
}

void OnRewardedFailedToLoadEvent(PlaywireSDKErrorEventArgs args)
{
    // ...
}

void OnRewardEarnedEvent(PlaywireSDKAdRewardEventArgs args) 
{
    Debug.Log("Ad reward earned type: " + args.Type + " amount: " + args.Amount.ToString());
}

```

See the list below for rewarded-related callbacks.

```csharp
... PlaywireSDKCallback {
    ... Rewarded {
        /// It is fired when the rewarded ad successfully loaded full screen content and ready to be presented.
        public static event Action<PlaywireSDKEventArgs> OnLoadedEvent

        /// It is fired when the rewarded ad failed to load full screen content.
        public static event Action<PlaywireSDKErrorEventArgs> OnFailedToLoadEvent

        /// It is fired when the rewarded ad presented full screen content.
        public static event Action<PlaywireSDKEventArgs> OnOpenedEvent

        /// It is fired when the rewarded ad failed to present full screen content.
        public static event Action<PlaywireSDKErrorEventArgs> OnFailedToOpenEvent

        /// It is fired when an rewarded ad dismissed full screen content and the user goes back to the application screen.
        public static event Action<PlaywireSDKEventArgs> OnClosedEvent

        /// It is fired when an impression has been recorded for the rewarded ad.
        public static event Action<PlaywireSDKEventArgs> OnRecordedImpressionEvent

        /// It is fired when a reward has been earned.
        public static event Action<PlaywireSDKAdRewardEventArgs> OnEarnedEvent

        /// It is fired when a click has been recorded for the rewarded ad.
        public static event Action<PlaywireSDKEventArgs> OnClickedEvent
    }
}
```

### Request for app open ads

To display an app open ad on your app, you must first request it and provide the ad unit.

When requesting an app open ad, we recommend that you do so in advance before planning to present it to your user as the loading process may take time.

```csharp
string AppOpenAdUnitId = "AppOpenAd";
PlaywireSDK.LoadAppOpenAd(AppOpenAdUnitId);
```

> **Note**: An app open ad is a one-time-use object, which means it must be loaded again after its shown. Use the `PlaywireSDK.IsAppOpenAdReady(string adUnitId)` method to check if the ad is ready to be presented.

An app open ad will time out after four hours. If you present an ad content that was requested more than four hours, it will no longer be valid and may not earn revenue.
To ensure you do not show an expired ad, you can check how long it has been since your ad loaded and reload it manually, or you may enable `AppOpenAdReloadOnExpiration` to let the `PlaywireSDK` monitors the ad expiration and take care about reloading the expired ad.

```csharp

string AppOpenAdUnitId = "AppOpenAd";

bool isEnabled = PlaywireSDK.GetAppOpenAdReloadOnExpiration(AppOpenAdUnitId);

if(!isEnabled) {
    PlaywireSDK.SetAppOpenAdReloadOnExpiration(AppOpenAdUnitId, true);
}
```

If the app open ad is loaded successfully, you would receive `PlaywireSDKCallback.AppOpenAd.OnLoadedEvent`. If not, you would receive `PlaywireSDKCallback.AppOpenAd.OnFailedToLoadEvent`.
In case the app open ad is ready to be displayed, you can present full screen content.

```csharp
string AppOpenAdUnitId = "AppOpenAd";
PlaywireSDK.ShowAppOpenAd(AppOpenAdUnitId);
```

> **Note**: The app open ad is presented only if it is loaded and not shown previously. Otherwise, `PlaywireSDKCallback.AppOpenAd.OnFailedToOpenEvent` is invoked.

As app open ads are designed to be shown when a user brings your app to the foreground, you need to listen to the application pause message. You can do it by implementing the [`OnApplicationPause(bool)`](https://docs.unity3d.com/ScriptReference/MonoBehaviour.OnApplicationPause.html) method, your app will be alerted to app launch and foregrounding events and be able to show the ad.

```csharp
public void OnApplicationPause(bool paused)
{
    string AppOpenAdUnitId = "AppOpenAd";
    
    // Display the app open ad when the app enters foreground
    if (!paused)
    {
        PlaywireSDK.ShowAppOpenAd(AppOpenAdUnitId);
    }
}
```

`PlaywireSDKCallback.AppOpenAd` provides 'app open ad'-related callbacks to inform you about an app open ad lifecycle. You can subscribe to be notified about events and how to handle them.

```csharp
void OnEnable () 
{
    // ...
    PlaywireSDKCallback.AppOpenAd.OnLoadedEvent += OnAppOpenAdLoadedEvent;
    PlaywireSDKCallback.AppOpenAd.OnFailedToLoadEvent += OnAppOpenAdFailedToLoadEvent;
    // ...
}

void OnAppOpenAdLoadedEvent(PlaywireSDKEventArgs args) 
{
    // ...
    bool isAppOpenAdReady = PlaywireSDK.IsAppOpenAdReady(args.AdUnitId);

    if (!isAppOpenAdReady) {
        // Load app open ad again or show error.
        return;
    }
    PlaywireSDK.ShowAppOpenAd(args.AdUnitId);
    // ...
}

void OnAppOpenAdFailedToLoadEvent(PlaywireSDKErrorEventArgs args)
{
    // ...
}
```

See the list below for 'app open ad'-related callbacks.

```csharp
... PlaywireSDKCallback {
    ... AppOpenAd {
        /// It is fired when the app open ad successfully loaded full screen content and ready to be presented.
        public static event Action<PlaywireSDKEventArgs> OnLoadedEvent

        /// It is fired when the app open ad failed to load full screen content.
        public static event Action<PlaywireSDKErrorEventArgs> OnFailedToLoadEvent

        /// It is fired when the app open ad presented full screen content.
        public static event Action<PlaywireSDKEventArgs> OnOpenedEvent

        /// It is fired when the app open ad failed to present full screen content.
        public static event Action<PlaywireSDKErrorEventArgs> OnFailedToOpenEvent

        /// It is fired when an app open ad dismissed full screen content and the user goes to the application.
        public static event Action<PlaywireSDKEventArgs> OnClosedEvent

        /// It is fired when an impression has been recorded for the app open ad.
        public static event Action<PlaywireSDKEventArgs> OnRecordedImpressionEvent

        /// It is fired when a click has been recorded for the app open ad.
        public static event Action<PlaywireSDKEventArgs> OnClickedEvent
    }
}
```

### Custom Targeting

If you require specifying the type of content of the ads that will be delivered you could tag your requests with specific words.

Tags are handled in the `PWTargeting` class. You can pass `Dictionary<string, string>` with targets, set and remove tags at desired indexes or using arrays.

```csharp
Dictionary<string, string> targets = new Dictionary<string, string>() {
    {"custom_key", "ad_unit"},
};

PlaywireSDKTargeting targeting = new PlaywireSDKTargeting();

// Add dictionary
targeting.Add(targets);

// Remove keys
string[] keys = new string[1] { "custom_key" };
targeting.Remove(keys);

// Set client tag at index 1
targeting.SetClientTag("custom_tag", 1);

// Remove client tag at index 1
targeting.RemoveClientTag(1);

// Clear all
targeting.Clear();
```

The custom targeting can be set at several levels:

1. **Config level**

    You can decide to tag a specific ad unit in the backend configuration, no code will be required in the application. Please contact your Account Manager for it.

2. **Global level**

    You can put tags in the global PlaywireSDK object. These tags will be applied to every request of every ad unit in your application.

    ```csharp
    Dictionary<string, string> targets = new Dictionary<string, string>() {
        {"global_key", "global"},
    };
    PlaywireSDKTargeting targeting = new PlaywireSDKTargeting();
    targeting.Add(targets);
    targeting.SetClientTag("global_tag", 1);

    PlaywireSDK.SetGlobalTargeting(targeting);
    ```

3. **Ad unit level**

    You can put tags in the ad unit level and they will be taken into account for any future requests on these ad units. In view ads like banners, changing tags after loading the ad will take effect in future refresh of ad content.

    ```csharp
    Dictionary<string, string> targets = new Dictionary<string, string>() {
        {"ad_unit_key", "ad_unit"},
    };
    PlaywireSDKTargeting targeting = new PlaywireSDKTargeting();
    targeting.Add(targets);
    targeting.SetClientTag("ad_unit_tag", 1);

    string AdUnitId = "AdUnitId";

    PlaywireSDK.SetBannerTargeting(AdUnitId, targeting);
    PlaywireSDK.SetInterstitialTargeting(AdUnitId, targeting);
    PlaywireSDK.SetRewardedTargeting(AdUnitId, targeting);
    PlaywireSDK.SetAppOpenAdTargeting(AdUnitId, targeting);
    ```

4. **Ad unit loading level**

    If you need to provide the custom targets which will be included in a single ad request, pass the `targeting` argument to the load method.

    ```csharp

    Dictionary<string, string> targets = new Dictionary<string, string>() {
        {"ad_unit_key", "ad_unit"},
    };
    PlaywireSDKTargeting targeting = new PlaywireSDKTargeting();
    targeting.Add(targets);

    string AdUnitId = "AdUnitId";

    PlaywireSDK.LoadBanner(AdUnitId, PlaywireSDKBase.AdPosition.BottomCenter, targeting);
    PlaywireSDK.LoadInterstitial(AdUnitId, targeting);
    PlaywireSDK.LoadRewarded(AdUnitId, targeting);
    PlaywireSDK.LoadAppOpenAd(AdUnitId, targeting);
    ```

### Logger

To start monitoring events inside the `Playwire Unity SDK` use logger to log events to the IDE console. The logs can contain information about event's name, ad unit parameters, ad server response, etc.

```csharp
PlaywireSDK.SetLogLevel(PlaywireSDKBase.LogLevel.Info);
```
