using PuppeteerSharp;
using PuppeteerSharp.Input;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace RobloxCookieTool
{
    /// <summary>
    /// Runs a tiny "action script" against an open Puppeteer <see cref="Page"/>.
    /// One command per line. Selectors are CSS selectors — an element with id="foo" is "#foo".
    ///
    /// Commands:
    ///   goto &lt;url&gt;              navigate to a URL
    ///   wait &lt;selector&gt;         wait until the selector appears
    ///   waitnav                     wait for the next navigation to finish
    ///   sleep &lt;ms&gt;              pause for N milliseconds
    ///   click &lt;selector&gt;        wait for, then click the element
    ///   clicktext &lt;text&gt;        wait for, then click the button/link whose visible text contains &lt;text&gt;
    ///   type &lt;selector&gt; &lt;text&gt;  wait for, then type text into the element
    ///   clear &lt;selector&gt;        empty an input field
    ///   press &lt;key&gt;             press a keyboard key (e.g. Enter, Tab)
    ///   eval &lt;javascript&gt;       run JavaScript in the page
    ///
    /// Blank lines and lines starting with # or // are ignored.
    /// </summary>
    public static class BrowserAutomation
    {
        /// <summary>Default wait for an element to appear before click/type (ms).</summary>
        public const int DefaultSelectorTimeout = 15000;

        /// <summary>Runs every command in <paramref name="script"/> in order, logging each line.</summary>
        public static async Task RunScript(Page page, string script, Action<string> log = null, CancellationToken token = default)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
            if (string.IsNullOrWhiteSpace(script)) return;

            foreach (string Raw in script.Replace("\r\n", "\n").Split('\n'))
            {
                token.ThrowIfCancellationRequested();

                string Line = Raw.Trim();
                if (Line.Length == 0 || Line.StartsWith("#") || Line.StartsWith("//")) continue;

                await RunLine(page, Line, log, token);
            }
        }

        /// <summary>Runs a single command line.</summary>
        public static async Task RunLine(Page page, string line, Action<string> log = null, CancellationToken token = default)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
            if (string.IsNullOrWhiteSpace(line)) return;

            line = line.Trim();

            // Split "verb" + "rest of line" (rest keeps its own spaces for type/eval/goto).
            int Sp = line.IndexOf(' ');
            string Verb = (Sp < 0 ? line : line.Substring(0, Sp)).ToLowerInvariant();
            string Rest = Sp < 0 ? string.Empty : line.Substring(Sp + 1).Trim();

            void Log(string s) { try { log?.Invoke(s); } catch { } }

            switch (Verb)
            {
                case "goto":
                    Require(Rest, "goto <url>");
                    Log($"goto {Rest}");
                    await page.GoToAsync(Rest, new NavigationOptions { Timeout = 60000, WaitUntil = new[] { WaitUntilNavigation.Load } });
                    break;

                case "wait":
                    Require(Rest, "wait <selector>");
                    Log($"wait {Rest}");
                    await page.WaitForSelectorAsync(Rest, new WaitForSelectorOptions { Timeout = DefaultSelectorTimeout });
                    break;

                case "waitnav":
                    Log("waitnav");
                    await page.WaitForNavigationAsync(new NavigationOptions { Timeout = 60000 });
                    break;

                case "sleep":
                    {
                        Require(Rest, "sleep <ms>");
                        if (!int.TryParse(Rest, out int Ms)) throw new FormatException($"sleep needs a number of milliseconds, got '{Rest}'.");
                        Log($"sleep {Ms}");
                        await Task.Delay(Ms, token);
                        break;
                    }

                case "click":
                    Require(Rest, "click <selector>");
                    Log($"click {Rest}");
                    await page.WaitForSelectorAsync(Rest, new WaitForSelectorOptions { Timeout = DefaultSelectorTimeout, Visible = true });
                    await page.ClickAsync(Rest);
                    break;

                case "clicktext":
                    {
                        Require(Rest, "clicktext <text>");
                        Log($"clicktext \"{Rest}\"");
                        // Wait until a button/link/role=button whose text contains Rest exists, then click it.
                        await page.WaitForFunctionAsync(
                            "(t) => Array.from(document.querySelectorAll('button, a, [role=\"button\"]'))" +
                            ".some(e => e.textContent && e.textContent.trim().includes(t))",
                            new WaitForFunctionOptions { Timeout = DefaultSelectorTimeout },
                            Rest);
                        bool Clicked = await page.EvaluateFunctionAsync<bool>(
                            "(t) => { const els = Array.from(document.querySelectorAll('button, a, [role=\"button\"]'))" +
                            ".filter(e => e.textContent); " +
                            "const el = els.find(e => e.textContent.trim() === t) || els.find(e => e.textContent.trim().includes(t)); " +
                            "if (el) { el.click(); return true; } return false; }",
                            Rest);
                        if (!Clicked) throw new Exception($"No clickable element with text '{Rest}' found.");
                        break;
                    }

                case "type":
                    {
                        // First token is the selector; the remainder (with spaces) is the text.
                        int S2 = Rest.IndexOf(' ');
                        if (S2 < 0) throw new FormatException("Usage: type <selector> <text>");
                        string Selector = Rest.Substring(0, S2);
                        string Text = Rest.Substring(S2 + 1);
                        Log($"type {Selector} \"{Text}\"");
                        await page.WaitForSelectorAsync(Selector, new WaitForSelectorOptions { Timeout = DefaultSelectorTimeout, Visible = true });
                        await page.TypeAsync(Selector, Text);
                        break;
                    }

                case "clear":
                    Require(Rest, "clear <selector>");
                    Log($"clear {Rest}");
                    await page.WaitForSelectorAsync(Rest, new WaitForSelectorOptions { Timeout = DefaultSelectorTimeout });
                    await page.EvaluateFunctionAsync(
                        "(sel) => { const el = document.querySelector(sel); if (el) { el.value = ''; el.dispatchEvent(new Event('input', { bubbles: true })); } }",
                        Rest);
                    break;

                case "press":
                    Require(Rest, "press <key>");
                    Log($"press {Rest}");
                    await page.Keyboard.PressAsync(Rest);
                    break;

                case "eval":
                    Require(Rest, "eval <javascript>");
                    Log($"eval {Rest}");
                    var ResultToken = await page.EvaluateExpressionAsync(Rest);
                    if (ResultToken != null && ResultToken.Type != Newtonsoft.Json.Linq.JTokenType.Null)
                        Log($"  => {ResultToken.ToString(Newtonsoft.Json.Formatting.None)}");
                    break;

                default:
                    throw new FormatException($"Unknown command '{Verb}'. Known: goto, wait, waitnav, sleep, click, clicktext, type, clear, press, eval.");
            }
        }

        private static void Require(string arg, string usage)
        {
            if (string.IsNullOrWhiteSpace(arg)) throw new FormatException("Usage: " + usage);
        }
    }
}
