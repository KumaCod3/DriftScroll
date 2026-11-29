# DriftScroll

A small Android app that scrolls other apps for you, slowly and smoothly, hands-free.

Open a long article, a feed or a document, tap ▼, and let it drift. Tap again (or swipe with your finger) to stop.

Built with **C# and .NET for Android** (no MAUI), using an Android Accessibility Service.

---

## Features

- **Floating ▲ / ▼ buttons** that sit on top of other apps
- **One tap to start, one tap to stop**: pressing either button while scrolling stops it
- **Touch to stop**: swiping the screen yourself interrupts the auto-scroll
- **Three speeds**: slow, medium, fast (remembered between launches)
- **Per-app control**: pick the apps where the panel should appear; it is hidden everywhere else
- **Draggable panel**: move it anywhere by dragging the buttons
- **Semi-transparent design** that stays out of the way
- **Always ready**: runs as an accessibility service, survives closing the app and restarting the phone
- **No ads, no accounts, no analytics**

## Download

Get the latest APK from the [**Releases**](../../releases) page.

> Requires **Android 7.0 (API 24)** or newer.

## Installation

1. Download the APK and open it on your phone. Allow installation from unknown sources if asked.
2. Open **DriftScroll**, then switch on **Pannello attivo** (Panel active). You will be sent to the Accessibility settings.
3. Go to **Settings → Accessibility → Installed apps** (or *Downloaded apps*), tap **DriftScroll** and turn it on.
4. In the app, tap **Scegli app** (Choose apps) and tick the apps where you want the panel to appear.
5. Open one of those apps: the ▲ / ▼ panel appears.

### If the Accessibility switch is greyed out

Android 13+ blocks sensitive permissions for apps installed outside the Play Store:

1. **Settings → Apps → DriftScroll**
2. Tap **⋮** (top right) → **Allow restricted settings**
3. Go back and enable the accessibility service.

Tip: if the option is missing, try enabling the service first so that the "restricted setting" message appears, then come back.

### Device-specific notes

**Samsung (One UI)**
- *Auto Blocker* can block USB debugging and installs from unknown sources. Turn it off, or disable the relevant sub-options, under **Settings → Security and privacy → Auto Blocker**.
- To keep the service alive: **Settings → Apps → DriftScroll → Battery → Unrestricted**, and disable *Put unused apps to sleep*.

**Xiaomi (MIUI / HyperOS)**
- Enable **Autostart** for DriftScroll.
- Set battery saver to **No restrictions**.
- Lock the app in the recent apps list (long-press its card → lock icon).
- If the panel does not appear, check *Display pop-up windows while running in the background*.

## How to use

| Action | Result |
|---|---|
| Tap ▼ | Start scrolling down |
| Tap ▲ | Start scrolling up |
| Tap ▼ or ▲ while scrolling | Stop |
| Swipe on the screen while scrolling | Stop |
| Drag a button | Move the panel |

Speed and app selection are in the main screen of the app.

## How it works

DriftScroll uses an [AccessibilityService](https://developer.android.com/reference/android/accessibilityservice/AccessibilityService):

- Scrolling is performed with `dispatchGesture`: a chain of short, slow swipes launched back to back to simulate continuous scrolling.
- The floating panel is a window of type `TYPE_ACCESSIBILITY_OVERLAY`, so no "Display over other apps" permission is needed.
- The service listens to window changes to know which app is in the foreground and shows the panel only in the apps you selected.
- A tiny invisible window with `FLAG_WATCH_OUTSIDE_TOUCH` detects when you touch the screen, so a swipe stops the auto-scroll.

## Privacy

- The app has **no network access code** and sends nothing anywhere.
- The accessibility service reads **only the package name** of the app in the foreground, to decide whether to show the panel. It does not read, store or transmit screen content, text or input.
- Settings (speed, selected apps) are stored locally on the device with `SharedPreferences`.

## Known limitations

- Each gesture is separate, so on some apps you may notice a very small pause between swipes.
- Stopping through the buttons is immediate, while stopping with a finger swipe can take up to the end of the current stroke.
- Some apps (banking apps, apps with protections) detect accessibility services and may ignore the gestures or block themselves.
- The service is disabled by Android after a force stop or after installing a new APK: re-enable it in Accessibility settings.
- Not intended for Google Play distribution: Play restricts the use of accessibility APIs to specific use cases.

## Build from source

Requirements:

- Visual Studio 2022/2026 with the **.NET Multi-platform App UI development** workload (includes .NET for Android), or the .NET SDK with `dotnet workload install android`
- .NET 10 SDK (the project targets `net10.0-android`)

```bash
git clone https://github.com/<your-username>/DriftScroll.git
cd DriftScroll
dotnet build -c Release
```

To produce a signed APK:

```bash
keytool -genkey -v -keystore driftscroll.keystore -alias driftscroll -keyalg RSA -keysize 2048 -validity 10000

dotnet publish -f net10.0-android -c Release \
  -p:AndroidPackageFormat=apk \
  -p:AndroidKeyStore=true \
  -p:AndroidSigningKeyStore=driftscroll.keystore \
  -p:AndroidSigningKeyAlias=driftscroll \
  -p:AndroidSigningKeyPass=YOUR_PASSWORD \
  -p:AndroidSigningStorePass=YOUR_PASSWORD
```

The APK is created in `bin/Release/net10.0-android/publish/`.

> Never commit your keystore or its password to the repository.

## Project structure

```
AutoScrollService.cs   Accessibility service: scrolling, floating panel, foreground app detection
MainActivity.cs        Main screen: panel switch and speed selection
AppListActivity.cs     App picker with checkboxes
Resources/layout/      Screens and floating panel layout
Resources/xml/         Accessibility service configuration
```

## Contributing

Issues and pull requests are welcome. If you report a bug, please include your device model, Android version and, if possible, the Logcat lines tagged `AutoScroll`.

## License

Released under the [MIT License](LICENSE). Add a `LICENSE` file to the repository (GitHub can create one for you from the "Add file" menu).

## AI assistance

This project was developed with the help of an AI assistant (Claude, by Anthropic).
The code was reviewed, tested on real devices and is maintained by the author.