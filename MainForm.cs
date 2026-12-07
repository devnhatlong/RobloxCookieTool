using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RobloxCookieTool
{
    public partial class MainForm : Form
    {
        public MainForm()
        {
            InitializeComponent();
            ApiKeyBox.Text = Settings.ApiKey;

            if (BoneVNAPI.HasKey) _ = RefreshBalance();
        }

        /// <summary>Formats a VND amount, e.g. 170800 -> "170.800₫".</summary>
        private static string Vnd(long amount) =>
            amount.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN")) + "₫";

        /// <summary>Queries the wallet balance for the current key and shows it next to the API key box.</summary>
        private async Task RefreshBalance()
        {
            SetBalanceText("Balance: …");

            try
            {
                var Result = await BoneVNAPI.GetBalance();
                SetBalanceText(Result.Ok
                    ? $"Balance: {Vnd(Result.Balance)}"
                    : $"Balance: error ({Result.Error})");
            }
            catch
            {
                SetBalanceText("Balance: error");
            }
        }

        private void SetBalanceText(string text)
        {
            if (InvokeRequired) { BeginInvoke((Action)(() => BalanceLabel.Text = text)); return; }
            BalanceLabel.Text = text;
        }

        private void SetStatus(string text)
        {
            if (InvokeRequired) { BeginInvoke((Action)(() => StatusLabel.Text = text)); return; }
            StatusLabel.Text = text;
        }

        /// <summary>Shows the download bar at the given percent; a negative value hides it.</summary>
        private void SetDownloadProgress(int percent)
        {
            if (InvokeRequired) { BeginInvoke((Action)(() => SetDownloadProgress(percent))); return; }

            if (percent < 0) { DownloadProgress.Visible = false; return; }

            DownloadProgress.Value = Math.Max(0, Math.Min(100, percent));
            DownloadProgress.Visible = true;
        }

        private void SaveKeyButton_Click(object sender, EventArgs e)
        {
            Settings.ApiKey = ApiKeyBox.Text.Trim();
            SetStatus("API key saved.");

            if (BoneVNAPI.HasKey) _ = RefreshBalance();
            else SetBalanceText("Balance: —");
        }

        private void ImportButton_Click(object sender, EventArgs e)
        {
            using (var Dialog = new OpenFileDialog { Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*", Title = "Import user:pass file" })
            {
                if (Dialog.ShowDialog() != DialogResult.OK) return;

                try
                {
                    string Content = File.ReadAllText(Dialog.FileName);
                    if (InputBox.TextLength > 0 && !InputBox.Text.EndsWith("\n")) InputBox.AppendText(Environment.NewLine);
                    InputBox.AppendText(Content);
                    SetStatus($"Imported {Dialog.FileName}");
                }
                catch (Exception ex) { MessageBox.Show($"Could not read file:\n{ex.Message}", "Import", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        /// <summary>
        /// Loads cookies from a previously-saved results file (user:pass:cookie per line, cookie starts
        /// with "_|WARNING:"). No API call, no charge — the accounts land ready for Open Browser / Export.
        /// </summary>
        private void LoadCookiesButton_Click(object sender, EventArgs e)
        {
            using (var Dialog = new OpenFileDialog { Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*", Title = "Load cookies file" })
            {
                if (Dialog.ShowDialog() != DialogResult.OK) return;

                List<CookieAccount> Accounts;
                try { Accounts = ParseCookieFile(File.ReadAllLines(Dialog.FileName)); }
                catch (Exception ex) { MessageBox.Show($"Could not read file:\n{ex.Message}", "Load Cookies", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }

                if (Accounts.Count == 0)
                {
                    MessageBox.Show("No cookie lines found. Expected 'user:pass:cookie' with the cookie starting with _|WARNING:.", "Load Cookies", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                ResultsList.Items.Clear();
                foreach (var Acc in Accounts)
                {
                    var Item = new ListViewItem(Acc.Username) { Tag = Acc };
                    Item.SubItems.Add(Acc.Status);
                    Item.SubItems.Add("—");
                    ResultsList.Items.Add(Item);
                }

                SetStatus($"Loaded {Accounts.Count} cookie(s) from {Dialog.FileName} (no charge).");
            }
        }

        /// <summary>Parses user:pass:cookie / user:cookie lines into accounts with the cookie already filled in.</summary>
        private static List<CookieAccount> ParseCookieFile(IEnumerable<string> lines)
        {
            var Accounts = new List<CookieAccount>();

            foreach (string Raw in lines)
            {
                string Line = Raw?.Trim();
                if (string.IsNullOrEmpty(Line)) continue;

                string Username, Password = "", Cookie;

                int Marker = Line.IndexOf("_|WARNING", StringComparison.Ordinal);
                if (Marker > 0)
                {
                    // "user:pass:" + cookie   (the password may not contain ':', so the prefix splits cleanly)
                    Cookie = Line.Substring(Marker).Trim();
                    var Prefix = Line.Substring(0, Marker).Split(':');
                    Username = Prefix.Length > 0 ? Prefix[0].Trim() : "";
                    if (Prefix.Length > 1) Password = Prefix[1];
                }
                else
                {
                    // Fallback: "user:cookie" with no warning marker.
                    int Colon = Line.IndexOf(':');
                    if (Colon <= 0) continue;
                    Username = Line.Substring(0, Colon).Trim();
                    Cookie = Line.Substring(Colon + 1).Trim();
                }

                if (string.IsNullOrEmpty(Username) || string.IsNullOrEmpty(Cookie)) continue;

                Accounts.Add(new CookieAccount { Username = Username, Password = Password, Cookie = Cookie, Status = "OK (file)" });
            }

            return Accounts;
        }

        private async void GetCookiesButton_Click(object sender, EventArgs e)
        {
            if (!BoneVNAPI.HasKey)
            {
                MessageBox.Show("Enter your BoneVN API key first, then click Save Key.", "No API key", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Parse user:pass lines
            var Accounts = new List<CookieAccount>();

            foreach (string Raw in InputBox.Lines)
            {
                string Line = Raw.Trim();
                if (!Line.Contains(":")) continue;

                Accounts.Add(new CookieAccount
                {
                    Username = Line.Substring(0, Line.IndexOf(':')),
                    Password = Line.Substring(Line.IndexOf(':') + 1),
                    Status = "pending"
                });
            }

            if (Accounts.Count == 0)
            {
                MessageBox.Show("No valid user:pass lines entered.", "Get Cookies", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetBusy(true);

            // Show the accounts immediately
            ResultsList.Items.Clear();
            foreach (var Acc in Accounts)
            {
                var Item = new ListViewItem(Acc.Username) { Tag = Acc };
                Item.SubItems.Add(Acc.Status);
                Item.SubItems.Add("—");
                ResultsList.Items.Add(Item);
            }

            try
            {
                var Lines = Accounts.Select(a => $"{a.Username}:{a.Password}").ToList();
                var Result = await BoneVNAPI.GetCookies(Lines, progress: SetStatus);

                if (!Result.Ok)
                {
                    MessageBox.Show($"Order failed ({Result.Error}):\n{Result.Message}", "BoneVN", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Map results back; the API echoes "account" as either username or user:pass
                foreach (ListViewItem Item in ResultsList.Items)
                {
                    var Acc = (CookieAccount)Item.Tag;
                    string Combo = $"{Acc.Username}:{Acc.Password}";

                    string Cookie = Lookup(Result.Cookies, Combo, Acc.Username);

                    if (!string.IsNullOrEmpty(Cookie))
                    {
                        Acc.Cookie = Cookie;
                        Acc.Status = "OK";
                    }
                    else
                    {
                        string Failed = Lookup(Result.Failed, Combo, Acc.Username);
                        string Skipped = Lookup(Result.Skipped, Combo, Acc.Username);
                        Acc.Status = Failed ?? (Skipped != null ? $"skipped:{Skipped}" : "no cookie");
                    }

                    Acc.Cost = LookupCost(Result.Charged, Combo, Acc.Username);

                    Item.SubItems[1].Text = Acc.Status;
                    Item.SubItems[2].Text = Acc.Cost > 0 ? Vnd(Acc.Cost) : "0₫";
                }

                int Ok = Accounts.Count(a => a.HasCookie);
                SetStatus($"Done: {Ok}/{Accounts.Count} cookies. Charged {Vnd(Result.ChargedAmount)}.");

                // Balance dropped by the charge — refresh it.
                _ = RefreshBalance();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Request error:\n{ex.Message}", "BoneVN", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private static string Lookup(Dictionary<string, string> dict, string combo, string username)
        {
            if (dict == null) return null;
            if (dict.TryGetValue(combo, out string v)) return v;
            if (dict.TryGetValue(username, out v)) return v;
            return null;
        }

        private static long LookupCost(Dictionary<string, long> dict, string combo, string username)
        {
            if (dict == null) return 0;
            if (dict.TryGetValue(combo, out long v)) return v;
            if (dict.TryGetValue(username, out v)) return v;
            return 0;
        }

        private async void OpenBrowserButton_Click(object sender, EventArgs e)
        {
            var Acc = SelectedAccount();

            if (Acc == null) { MessageBox.Show("Select an account in the list first.", "Open Browser", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (!Acc.HasCookie) { MessageBox.Show("That account has no cookie yet. Run Get Cookies first.", "Open Browser", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }

            OpenBrowserButton.Enabled = false;

            try
            {
                var Session = await CookieBrowser.Open(Acc.Cookie, url: "https://www.roblox.com/my/account#!/security", progress: SetStatus, downloadPercent: SetDownloadProgress);

                // Open a control window so this browser can be automated (scripted or step-by-step).
                var Automation = new AutomationForm(Session, Acc.Username);
                Automation.Show(this);
            }
            catch (Exception ex) { MessageBox.Show($"Could not open browser:\n{ex.Message}", "Open Browser", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            finally { OpenBrowserButton.Enabled = true; }
        }

        private void CopyCookieButton_Click(object sender, EventArgs e)
        {
            var Acc = SelectedAccount();

            if (Acc == null || !Acc.HasCookie) { MessageBox.Show("Select an account that has a cookie.", "Copy Cookie", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }

            Clipboard.SetText(Acc.Cookie);
            SetStatus($"Cookie for {Acc.Username} copied.");
        }

        private void ExportButton_Click(object sender, EventArgs e)
        {
            var WithCookies = ResultsList.Items.Cast<ListViewItem>().Select(i => (CookieAccount)i.Tag).Where(a => a.HasCookie).ToList();

            if (WithCookies.Count == 0) { MessageBox.Show("No cookies to export yet.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }

            using (var Dialog = new SaveFileDialog { Filter = "Text files (*.txt)|*.txt", Title = "Export cookies", FileName = "cookies.txt" })
            {
                if (Dialog.ShowDialog() != DialogResult.OK) return;

                var Sb = new StringBuilder();
                foreach (var Acc in WithCookies) Sb.AppendLine($"{Acc.Username}:{Acc.Cookie}");

                try
                {
                    File.WriteAllText(Dialog.FileName, Sb.ToString());
                    SetStatus($"Exported {WithCookies.Count} cookie(s) to {Dialog.FileName}");
                }
                catch (Exception ex) { MessageBox.Show($"Could not write file:\n{ex.Message}", "Export", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        private CookieAccount SelectedAccount() =>
            ResultsList.SelectedItems.Count > 0 ? (CookieAccount)ResultsList.SelectedItems[0].Tag : null;

        private void SetBusy(bool busy)
        {
            GetCookiesButton.Enabled = !busy;
            ImportButton.Enabled = !busy;
            GetCookiesButton.Text = busy ? "Working..." : "Get Cookies";
        }
    }
}
