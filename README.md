# DriftScroll

**Hands-free auto-scroll for Android.** A floating ▲ / ▼ panel that slowly and smoothly scrolls any app for you: articles, feeds, ebooks, documents, recipes, sheet music.

[![Latest release](https://img.shields.io/github/v/release/KumaCod3/DriftScroll)](../../releases/latest)
[![License: MIT](https://img.shields.io/github/license/KumaCod3/DriftScroll)](LICENSE)
![Android 7.0+](https://img.shields.io/badge/Android-7.0%2B-green)

<table>
  <tr>
    <td align="center"><img src="assets/MainMenu.jpg" width="240" alt="DriftScroll main screen"><br><sub>Main screen</sub></td>
    <td align="center"><img src="assets/ChooseApp.jpg" width="240" alt="Choosing the apps where the panel appears"><br><sub>Choose the apps</sub></td>
    <td align="center"><img src="assets/ScrollExample.jpg" width="240" alt="The floating panel on top of Chrome"><br><sub>The panel on top of Chrome</sub></td>
  </tr>
</table>

Open something long, tap ▼ and let it drift. Tap again, or touch the screen, to stop.

Built with **C# and .NET for Android** (no MAUI) on top of an Android Accessibility Service.

---

## Why DriftScroll?

- Reading a long article or an ebook with your hands busy (cooking, eating, playing an instrument)
- Following a script, lyrics or sheet music while you perform
- Letting a feed or document scroll at a comfortable pace
- Reducing repetitive swiping for people who find it tiring or difficult

## Features

- **Floating ▲ / ▼ buttons** above other apps
- **One tap to start, one tap to stop**: pressing either button while scrolling stops it
- **Touch to stop**: swiping the screen yourself interrupts the auto-scroll
- **Three speeds**: slow, medium, fast (remembered between launches)
- **Per-app control**: choose the apps where the panel appears; it stays hidden everywhere else
- **Draggable panel** with semi-transparent buttons
- **Always ready**: runs as an accessibility service and survives closing the app and restarting the phone
- **No ads, no accounts, no analytics, no internet permission**

## Download

Get the latest APK from the [**Releases**](../../releases/latest) page.

> Requires **Android 7.0 (API 24)** or newer.

## Installation

1. Download `DriftScroll-<version>.apk` and open it. Allow installation from unknown sources if asked.
2. Open **DriftScroll**. Turn on the panel switch: you will be taken to the Accessibility settings.
3. Go to **Settings → Accessibility → Installed apps** (or *Downloaded apps*), tap **DriftScroll** and enable it.
4. Back in the app, tap **Choose apps** and tick the apps where the panel should appear.
5. Open one of those apps: the ▲ / ▼ panel appears.

### The Accessibility switch is greyed out

Android 13+ blocks sensitive permissions for apps installed outside the Play Store:

1. **Settings → Apps → DriftScroll**
2. Tap **⋮** (top right) → **Allow restricted settings**
3. Return to Accessibility and enable the service.

If the option is missing, try enabling the service first so that the "restricted setting" message appears, then come back.

### Device-specific notes

**Samsung (One UI)**
- *Auto Blocker* can block installs from unknown sources and USB debugging. Disable it, or its relevant options, in **Settings → Security and privacy → Auto Blocker**.
- To keep the service alive: **Settings → Apps → DriftScroll → Battery → Unrestricted**, and turn off *Put unused apps to sleep*.

**Xiaomi (MIUI / HyperOS)**
- Enable **Autostart** for DriftScroll.
- Set battery saver to **No restrictions**.
- Lock the app in the recent apps list (long-press its card → lock icon).
- If the panel does not appear, check *Display pop-up windows while running in the background*.

## Usage

| Action | Result |
|---|---|
| Tap ▼ | Start scrolling down |
| Tap ▲ | Start scrolling up |
| Tap ▼ or ▲ while scrolling | Stop |
| Swipe the screen while scrolling | Stop |
| Drag a button | Move the panel |

Speed and app selection are in the main screen of the app.

## Troubleshooting

| Problem | What to try |
|---|---|
| The panel does not appear | Check the app is ticked in *Choose apps*, the panel switch is on, and the service is enabled in Accessibility. Then switch to another app and back. |
| The panel disappears after some time | Set battery usage to *Unrestricted* (see device notes above). |
| The service turned itself off | Android disables accessibility services after a force stop or an app update. Enable it again. |
| Scrolling does nothing in a specific app | Some apps (banking, protected apps) ignore or block accessibility gestures. |
| A tap sometimes opens an item while I stop with a swipe | A known limitation: the automatic gesture can overlap with your finger. Using the panel buttons to stop avoids it. |

## How it works

DriftScroll uses an [AccessibilityService](https://developer.android.com/reference/android/accessibilityservice/AccessibilityService):

- Scrolling is performed with `dispatchGesture`: a chain of short, slow swipes launched back to back to simulate continuous scrolling.
- The floating panel is a window of type `TYPE_ACCESSIBILITY_OVERLAY`, so no "Display over other apps" permission is needed.
- The service listens to window changes to know which app is in the foreground, and shows the panel only in the apps you selected.
- A tiny invisible window with `FLAG_WATCH_OUTSIDE_TOUCH` detects when you touch the screen, so a swipe stops the auto-scroll.

## Privacy

- The app does **not** request the `INTERNET` permission and sends nothing anywhere.
- When you enable the service, Android shows a warning that accessibility services can observe screen content. DriftScroll reads **only the package name** of the app in the foreground, to decide whether to show the panel. It does not read, store or transmit screen content, text or input.
- Settings (speed, selected apps, panel on/off) are stored locally on the device with `SharedPreferences`.

## Known limitations

- Each gesture is separate, so some apps may show a very small pause between swipes.
- Stopping with the panel buttons is immediate. Stopping with a finger swipe may let the current stroke finish first.
- Not intended for Google Play: Play restricts accessibility APIs to specific use cases. APK distribution via GitHub Releases only.

## Build from source

Requirements:

- Visual Studio 2022/2026 with the **.NET Multi-platform App UI development** workload (includes .NET for Android), or the .NET SDK with `dotnet workload install android`
- .NET 10 SDK (the project targets `net10.0-android`)

```bash
git clone https://github.com/KumaCod3/DriftScroll.git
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

> Never commit your keystore or its password. Always sign updates with the same key, or Android will refuse to update an installed copy.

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