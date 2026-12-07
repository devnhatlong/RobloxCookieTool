# Roblox Cookie Tool

Standalone WinForms tool (.NET Framework 4.7.2) that takes Roblox `user:pass` accounts,
fetches their `.ROBLOSECURITY` cookies via the bonevn.net `getcookie` API, and opens a
Chromium browser already logged in (cookie login, via PuppeteerSharp).

## Build

```powershell
cd D:\Project\RobloxCookieTool
dotnet build -c Release
```

Output: `bin\Release\net472\RobloxCookieTool.exe` (with all dependency DLLs beside it).

## Use

1. Run `RobloxCookieTool.exe`.
2. Paste your BoneVN API key in the **API Key** box and click **Save Key** (stored in `settings.ini` next to the exe).
3. Enter accounts in the big box, one `user:pass` per line — or click **Import File...** to load a `.txt`.
4. Click **Get Cookies**. Progress shows at the bottom; results fill the list (Username / Status).
5. Select an account, then:
   - **Open Browser (Cookie Login)** — launches Chromium logged in with that cookie. First run downloads Chromium (~150MB).
   - **Copy Cookie** — copies the `.ROBLOSECURITY` cookie to the clipboard.
   - **Export...** — saves all fetched cookies to a file as `username:cookie` lines.

## Notes

- The API key is stored in plain text in `settings.ini`. Keep it private.
- Chromium is downloaded once by PuppeteerSharp and cached under your local app data.
- The cookie-login technique mirrors the original Roblox Account Manager's `AccountBrowser`.
