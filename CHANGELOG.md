# Changelog

## 1.1.2 — 2026-12-22

- Side panel in the "Always" mode no longer disappears after an update because of an old "hide until a new giveaway" (up to 1.1.0 that mode ignored it)

## 1.1.1 — 2026-12-22

- Settings: long options in the switches are no longer cut ("When there is something to claim" in Widgets): every option is as wide as its own text
- Side panel in the "Always" mode: the × (hide until a new giveaway) did nothing, now it hides the panel until a new giveaway; choosing "Always" again shows it at once

## 1.1.0 — 2026-12-21

- Look: the window is shorter (1080x560 instead of 1120x720); "received" is shown once per game ("Received 3 of 3") instead of four times (no progress bar, no badge on the card, no pill per account); no number badges on accounts; lists use thin dividers instead of striped rows
- Quick-action cards are gone: when everything is received the game card offers "Check giveaways now"; "Open log" and "Show side panel" moved to the footer
- Status block shows Internet and Accounts; WebView2 and Updates appear only when something needs attention
- First load: the home view shows a placeholder card of the same size while the first check runs (no empty text, no jump when offers arrive)
- Side panel, collapsed: a 40 x 80 px tab flush with the screen edge and centred on it, two 40 x 40 zones: "open" (bright, with the number of games still to claim, or a grey check when all are received) and "hide until new"; tooltips on both. Open: content height (580 px) centred on the edge, one "Received 3 of 3" line, buttons 40 px, a placeholder card while the first check runs, no icons in the "Soon" list
- Accounts and Settings use the full window width (the right-hand list is shown on Home and Giveaways only); switches are neutral grey, buttons, switches and segments are 40 px high; "Add account" is the one bright button on the Accounts tab
- Icon: a green rounded tile filling the whole icon (same size as the other tools), the number of games still to claim in an orange circle in the corner ("9+" above nine)
- Placeholders pulse every 900 ms, one shared timer
- The README screenshot is shown in the language of the README: `docs/en|ru|uk/main.png` (before, all three READMEs showed the Russian window); `--lang=en|ru|uk` previews another language
- The tray icon is shown next to the clock (not under "^") on first start; hiding it later is respected
- `--preview` opens a second copy for looking at the window; `--skel` keeps the loading state; `--panel` opens the side panel (`--tab` collapsed, `--pending` with something to claim); `--demo` replaces account names when drawing (for screenshots, nothing is saved)

## 1.0.5 — 2026-12-21

- Giveaways and History: the game title opens its Epic page (↗); older history entries open Epic's store search for the title

## 1.0.4 — 2026-12-21

- Accounts no longer look signed out a day after sign-in: Epic's sign-in lasts 8 hours, so the claim page now opens through Epic's sign-in page, which renews it with Epic's "remember me" cookie, without a password

## 1.0.3 — 2026-12-21

- Fixed: setup never turned on autostart (the check ran against the setup copy in Downloads, not the installed exe)
- Autostart, Start menu shortcut and uninstall entry are re-registered on every start of the installed app: FreeDrop starts with Windows in the tray even if the entry was lost
- Started by a packaged (MSIX) app, FreeDrop starts itself again outside the package: before, its settings, accounts and autostart went into that app's private registry and AppData and were invisible to FreeDrop started from Windows

## 1.0.2 — 2026-12-20

- Silent install and uninstall for package managers: `FreeDrop.exe --install --silent`, `--uninstall --silent` (QuietUninstallString in Settings → Apps)
- Every update check result and error is written to the log (it was silent)

## 1.0.1 — 2026-12-20

- Update notice: version and update state in the footer, "Update to x" button, a banner on Home and a one-time tray notice when a new version is out
- If claiming gets stuck and a newer version exists, FreeDrop asks to update (Epic may have changed its page); otherwise it points to GitHub Issues
- Two claim modes as an explicit choice in Settings and Setup: Manual — by Epic's rules (default) and Automatic — ban risk; manual mode also notices success and moves to the next account
- Log opens in its own window inside the app
- Game card fits narrow windows; text in pills, circles and buttons is centred; the status dot sits on the tab line
- "Recent activity" shows changes only, not every routine check
- Side panel: show only while something is left to claim / always / never, monitor choice, "Hide until a new giveaway"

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
