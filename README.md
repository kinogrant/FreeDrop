<p align="center"><img src="docs/banner.png" alt="FreeDrop"></p>

<h1 align="center">FreeDrop</h1>

<p align="center"><b>Claim free Epic Games Store giveaways on all your accounts in one click.</b><br>Free, open-source Windows 10/11 tray app. It watches Epic's weekly and holiday giveaways, notifies you, and claims the game on each of your own accounts one by one — no logging out and back in. Passwords stay on Epic's website; there are no servers of ours and no telemetry.</p>

<p align="center"><a href="https://github.com/kinogrant/FreeDrop/releases/latest/download/FreeDrop.exe"><b>⬇ Download FreeDrop.exe</b></a> · <a href="https://sudorgin.net/catalog/freedrop/">Program page</a> · <a href="https://sudorgin.net/catalog/freedrop/#reviews">Leave a review</a> · <a href="README.ru.md">Русский</a> · <a href="README.uk.md">Українська</a></p>

<p align="center">
  <a href="https://github.com/kinogrant/FreeDrop/releases/latest"><img src="https://img.shields.io/github/v/release/kinogrant/FreeDrop?label=release" alt="Release"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-2fc477" alt="Windows 10/11">
  <img src="https://img.shields.io/badge/license-MIT-blue" alt="MIT">
  <img src="https://img.shields.io/badge/telemetry-none-2fc477" alt="No telemetry">
  <img src="https://img.shields.io/badge/lang-EN%20%7C%20RU%20%7C%20UA-lightgrey" alt="EN RU UA">
</p>

## Features

- **Several accounts, one button.** Each account has its own browser profile, so you sign in once and never switch accounts again.
- **Windows notification** with cover, time left and how many accounts still need the game; **side panel** at the screen edge that shows only while something is left to claim.
- **Two claim modes** (Settings → Giveaways): *Manual — by Epic's rules* (default): you press "Get" and "Add to library", FreeDrop notices success and moves to the next account. *Automatic — ban risk*:  FreeDrop can press Epic's own "Get" and "Add to library" buttons for you. Off by default, see the warning below. Captchas are always yours.
- **Statuses per account**: received, marked by you, not received, sign-in needed.
- **Light**: ~60 MB RAM and ~0% CPU in the tray; the browser runs only while a sign-in or claim window is open. Quiet during full-screen games.
- **Verified updates** from GitHub: signed manifest (RSA-SHA256) + SHA-256 + no downgrade.
- English, Russian, Ukrainian. Per-user install, no admin rights. Uninstall from Settings → Apps.

<p align="center"><img src="docs/en/main.png" width="820" alt="FreeDrop"></p>

## Security and privacy

- You sign in **on the Epic Games website** inside a Microsoft Edge WebView2 window. FreeDrop does not ask for, read or store your password; password saving and autofill are turned off.
- Sessions are stored only on your PC in `%LOCALAPPDATA%\FreeDrop`, encrypted by Edge with your Windows account key. Other Windows users cannot read them; malware running as you could — as with any browser.
- FreeDrop runs its scripts only on Epic store pages, never on sign-in pages. Only https pages open in its windows.
- Network: Epic's public giveaway list, Epic pages, GitHub for updates. Nothing else. No accounts of ours, no analytics.
- The exe is not code-signed yet, so Windows SmartScreen may warn. The source is here; every release lists its SHA-256.

## ⚠️ Epic's rules — read this

Epic's Terms of Service say every account must be your own (§2), forbid bot software that automates your use (§4), and allow Epic to act against all accounts of one person (§14b). With auto-press off, you press Epic's buttons yourself and FreeDrop only opens the right page. If you turn auto-press on, you do it at your own risk. FreeDrop is not affiliated with Epic Games.

## How to use

1. Download and run FreeDrop.exe, choose what to show, press Install.
2. Accounts → Add account → sign in on the Epic site (once per account).
3. When a giveaway starts, press **Start claiming** in the notification or the app.

## FAQ

**2FA and Google/Apple sign-in?** Yes — it is Epic's own sign-in page, with its pop-up windows.

**Captcha?** If Epic shows one, solve it; FreeDrop waits.

**Mystery games?** Yes: holiday mystery giveaways open the game page instead of checkout.

**Will it claim while I sleep?** No. FreeDrop claims only when you press the button.

## Build from source

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
dist\FreeDrop.exe --selftest tests\fixtures\free-games-2026-12-20.json
```

`lib\` — Microsoft WebView2 SDK 1.0.4370.26 (NuGet, Microsoft-signed, checked by build.ps1). `--portable` runs without installing; `--install --silent` / `--uninstall --silent` for scripts and package managers.

## Author

FreeDrop is made by **Valerii Sudorgin**. [Program page](https://sudorgin.net/catalog/freedrop/), [leave a review](https://sudorgin.net/catalog/freedrop/#reviews), [other tools and plugins](https://sudorgin.net/catalog/), [Telegram](https://t.me/kinogrant).

## License

MIT © 2026 kinogrant
