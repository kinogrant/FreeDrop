# Changelog

## 1.0.0 — 2026-12-20

First public release.

- Watches Epic Games Store free giveaways (public list, no sign-in), including holiday mystery games
- Several Epic accounts, each in its own WebView2 browser profile: sign in once on Epic's site (Google, Apple, Xbox, PlayStation sign-in and 2FA work)
- Start claiming: accounts one by one with a short pause, success noticed on Epic's page ("In library", "Last step")
- Two claim modes: Manual — by Epic's rules (default) and Automatic — ban risk (FreeDrop presses "Get" and "Add to library"; captchas are always yours)
- Windows notification with cover and time left; side panel only while something is left to claim; choice of monitor; quiet in full-screen games
- Statuses per account: received, marked by you, not received, sign-in needed; history of giveaways
- ~60 MB RAM, ~0% CPU in the tray; the browser runs only while a sign-in or claim window is open
- Updates from GitHub verified by a signed manifest (RSA-SHA256), SHA-256 and no downgrade
- English, Russian, Ukrainian; per-user install without admin rights
