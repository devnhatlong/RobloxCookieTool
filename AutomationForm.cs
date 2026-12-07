using PuppeteerSharp;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RobloxCookieTool
{
    /// <summary>
    /// Control window for a single open Chromium session. Offers both a scripted run
    /// (a list of commands) and single manual steps, driven by <see cref="BrowserAutomation"/>.
    /// </summary>
    public partial class AutomationForm : Form
    {
        private readonly BrowserSession _session;
        private readonly string _title;
        private CancellationTokenSource _cts;

        public AutomationForm(BrowserSession session, string title)
        {
            InitializeComponent();

            _session = session ?? throw new ArgumentNullException(nameof(session));
            _title = title;
            Text = $"Browser Automation — {title}";

            foreach (var Cmd in new[] { "goto", "wait", "waitnav", "sleep", "click", "clicktext", "type", "clear", "press", "eval" })
                ActionCombo.Items.Add(Cmd);
            ActionCombo.SelectedItem = "click";

            ScriptBox.Text = string.Join(Environment.NewLine, new[]
            {
                "# Example — edit freely. One command per line.",
                "# goto https://www.roblox.com/home",
                "# wait #navbar-robux",
                "# click #nav-settings",
                "# type #search-input hello world",
                "# press Enter",
            });

            Log($"Ready. Controlling the browser opened for {title}.");
        }

        private Page Page => _session.Page;

        private void Log(string text)
        {
            if (InvokeRequired) { BeginInvoke((Action)(() => Log(text))); return; }
            LogBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}");
        }

        private bool EnsureAlive()
        {
            if (Page != null && !Page.IsClosed) return true;
            MessageBox.Show("The browser page is closed. Reopen the browser from the main window.", "Automation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private void SetRunning(bool running)
        {
            RunScriptButton.Enabled = !running;
            RunStepButton.Enabled = !running;
            StopButton.Enabled = running;
        }

        private async void RunScriptButton_Click(object sender, EventArgs e)
        {
            if (!EnsureAlive()) return;

            string Script = ScriptBox.Text;
            if (string.IsNullOrWhiteSpace(Script)) { Log("Nothing to run — script is empty."); return; }

            _cts = new CancellationTokenSource();
            SetRunning(true);
            Log("--- Running script ---");

            try
            {
                await BrowserAutomation.RunScript(Page, Script, Log, _cts.Token);
                Log("--- Script finished ---");
            }
            catch (OperationCanceledException) { Log("--- Stopped ---"); }
            catch (Exception ex) { Log($"ERROR: {ex.Message}"); }
            finally
            {
                SetRunning(false);
                _cts?.Dispose();
                _cts = null;
            }
        }

        private async void RunStepButton_Click(object sender, EventArgs e)
        {
            if (!EnsureAlive()) return;

            string Verb = ActionCombo.SelectedItem as string;
            if (string.IsNullOrEmpty(Verb)) { Log("Pick an action first."); return; }

            string Line = BuildLine(Verb, SelectorBox.Text.Trim(), ValueBox.Text);
            if (Line == null) return;

            _cts = new CancellationTokenSource();
            SetRunning(true);

            try
            {
                await BrowserAutomation.RunLine(Page, Line, Log, _cts.Token);
            }
            catch (OperationCanceledException) { Log("--- Stopped ---"); }
            catch (Exception ex) { Log($"ERROR: {ex.Message}"); }
            finally
            {
                SetRunning(false);
                _cts?.Dispose();
                _cts = null;
            }
        }

        /// <summary>Builds a script command line from the manual action + selector + value fields.</summary>
        private string BuildLine(string verb, string selector, string value)
        {
            switch (verb)
            {
                case "goto":
                case "sleep":
                case "press":
                case "eval":
                case "clicktext":
                    if (string.IsNullOrWhiteSpace(value)) { Log($"'{verb}' needs a value in the Value field."); return null; }
                    return $"{verb} {value}";

                case "waitnav":
                    return "waitnav";

                case "wait":
                case "click":
                case "clear":
                    if (string.IsNullOrWhiteSpace(selector)) { Log($"'{verb}' needs a selector."); return null; }
                    return $"{verb} {selector}";

                case "type":
                    if (string.IsNullOrWhiteSpace(selector)) { Log("'type' needs a selector."); return null; }
                    return $"type {selector} {value}";

                default:
                    Log($"Unknown action '{verb}'.");
                    return null;
            }
        }

        private void StopButton_Click(object sender, EventArgs e) => _cts?.Cancel();

        private void ClearLogButton_Click(object sender, EventArgs e) => LogBox.Clear();
    }
}
