using PuppeteerExtraSharp;
using PuppeteerExtraSharp.Plugins.ExtraStealth;
using PuppeteerSharp;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace RobloxCookieTool
{
    /// <summary>A live Chromium session: the browser and its first page, kept so the caller can automate it.</summary>
    public sealed class BrowserSession
    {
        public Browser Browser;
        public Page Page;
    }

    /// <summary>
    /// Opens a Chromium window already logged in to Roblox by injecting the .ROBLOSECURITY cookie,
    /// the same technique the original Account Manager uses for cookie login.
    /// </summary>
    public static class CookieBrowser
    {
        private static readonly BrowserFetcher Fetcher = new BrowserFetcher(Product.Chrome);

        /// <summary>True once a local Chromium build is available (downloaded if needed).</summary>
        public static async Task EnsureChromium(Action<string> progress = null, Action<int> downloadPercent = null)
        {
            if (Fetcher.LocalRevisions().Any()) return;

            progress?.Invoke("Downloading Chromium (first run only, ~150MB)...");

            int LastPercent = -1;
            System.Net.DownloadProgressChangedEventHandler Handler = (s, e) =>
            {
                int Percent = e.TotalBytesToReceive > 0
                    ? (int)(e.BytesReceived * 100 / e.TotalBytesToReceive)
                    : e.ProgressPercentage;
                if (Percent == LastPercent) return;
                LastPercent = Percent;

                downloadPercent?.Invoke(Percent);
                progress?.Invoke($"Downloading Chromium (first run only)... {Percent}% ({e.BytesReceived / 1048576} / {e.TotalBytesToReceive / 1048576} MB)");
            };

            Fetcher.DownloadProgressChanged += Handler;
            try { await Fetcher.DownloadAsync(BrowserFetcher.DefaultChromiumRevision); }
            finally
            {
                Fetcher.DownloadProgressChanged -= Handler;
                downloadPercent?.Invoke(-1);
            }

            progress?.Invoke("Chromium ready.");
        }

        /// <summary>
        /// Launches a browser, sets the cookie, and navigates to Roblox (logged in).
        /// The browser stays open; it is not disposed here. Returns the live session so the
        /// caller can drive automation (see <see cref="BrowserAutomation"/>).
        /// </summary>
        public static async Task<BrowserSession> Open(string securityToken, string url = "https://www.roblox.com/home", Action<string> progress = null, Action<int> downloadPercent = null)
        {
            if (string.IsNullOrWhiteSpace(securityToken))
                throw new ArgumentException("Empty cookie.", nameof(securityToken));

            await EnsureChromium(progress, downloadPercent);

            progress?.Invoke("Launching browser...");

            var Options = new LaunchOptions
            {
                Headless = false,
                DefaultViewport = null,
                IgnoreHTTPSErrors = true,
                Args = new[] { "--disable-web-security", "--window-size=880,740" }
            };

            var Browser = (Browser)await new PuppeteerExtra().Use(new StealthPlugin()).LaunchAsync(Options);
            var Page = (Page)(await Browser.PagesAsync())[0];

            await Page.SetUserAgentAsync("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/111.0.0.0 Safari/537.36");

            await Page.SetCookieAsync(new CookieParam
            {
                Name = ".ROBLOSECURITY",
                Domain = ".roblox.com",
                Expires = (DateTime.Now.AddYears(1) - DateTime.MinValue).TotalSeconds,
                HttpOnly = true,
                Secure = true,
                Url = "https://roblox.com",
                Value = securityToken
            });

            progress?.Invoke("Opening Roblox...");

            try { await Page.GoToAsync(url, new NavigationOptions { Referer = "https://google.com/", Timeout = 300000 }); }
            catch { /* navigation timeouts are non-fatal; the window stays open */ }

            // Best-effort: dismiss the Roblox cookie-consent banner by clicking "Decline All".
            // Decline All is the secondary-styled button (btn-secondary-lg); Accept All is btn-cta-lg.
            try
            {
                const string DeclineSelector = ".cookie-btn-float button.btn-secondary-lg";
                await Page.WaitForSelectorAsync(DeclineSelector, new WaitForSelectorOptions { Timeout = 8000, Visible = true });
                await Page.ClickAsync(DeclineSelector);
                progress?.Invoke("Dismissed cookie banner (Decline All).");
            }
            catch { /* banner may not appear; ignore */ }

            // Best-effort: click "Log Out of All Other Sessions" on the security page.
            // The button has no stable id/class, so match it by its visible text.
            try
            {
                const string ButtonText = "Log Out of All Other Sessions";
                await Page.WaitForFunctionAsync(
                    "(t) => Array.from(document.querySelectorAll('button')).some(b => b.textContent && b.textContent.trim().includes(t))",
                    new WaitForFunctionOptions { Timeout = 10000 },
                    ButtonText);
                await Page.EvaluateFunctionAsync(
                    "(t) => { const b = Array.from(document.querySelectorAll('button')).find(x => x.textContent && x.textContent.trim().includes(t)); if (b) b.click(); }",
                    ButtonText);
                progress?.Invoke("Clicked 'Log Out of All Other Sessions'.");

                // Confirmation dialog: click the "Log Out" button. Match the text EXACTLY so we don't
                // re-hit "Log Out of All Other Sessions" (which also contains "Log Out").
                const string ConfirmText = "Log Out";
                await Page.WaitForFunctionAsync(
                    "(t) => Array.from(document.querySelectorAll('button')).some(b => b.textContent && b.textContent.trim() === t)",
                    new WaitForFunctionOptions { Timeout = 8000 },
                    ConfirmText);
                await Page.EvaluateFunctionAsync(
                    "(t) => { const b = Array.from(document.querySelectorAll('button')).find(x => x.textContent && x.textContent.trim() === t); if (b) b.click(); }",
                    ConfirmText);
                progress?.Invoke("Confirmed log out of all other sessions.");
            }
            catch { /* button or dialog may be absent; ignore */ }

            progress?.Invoke("Browser opened.");

            return new BrowserSession { Browser = Browser, Page = Page };
        }
    }
}
