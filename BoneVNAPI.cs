using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RobloxCookieTool
{
    /// <summary>
    /// Client for the bonevn.net developer API (https://api.bonevn.net).
    /// Implements the <c>getcookie</c> service: submit user:pass lines, poll the order,
    /// and download the returned .ROBLOSECURITY cookies.
    /// </summary>
    public static class BoneVNAPI
    {
        private static readonly RestClient Client = new RestClient(new RestClientOptions("https://api.bonevn.net")
        {
            ThrowOnAnyError = false,
            MaxTimeout = 60000
        });

        public static string ApiKey => Settings.ApiKey;

        public static bool HasKey => !string.IsNullOrWhiteSpace(ApiKey);

        public class OrderResult
        {
            public bool Ok;
            public string Error;
            public string Message;
            public string OrderId;

            /// <summary>Per-account cookies, keyed by the "account" the API echoes back (may be username or user:pass).</summary>
            public Dictionary<string, string> Cookies = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, string> Failed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, string> Skipped = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            /// <summary>Amount charged for each account that was billed (VND), keyed like <see cref="Cookies"/>. Absent = not billed.</summary>
            public Dictionary<string, long> Charged = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

            /// <summary>Total amount actually charged for the order (VND).</summary>
            public long ChargedAmount;
            public int BillableCount;
            public string Currency = "VND";
        }

        public class BalanceResult
        {
            public bool Ok;
            public string Error;
            public string Message;
            public long Balance;
            public string Currency = "VND";
        }

        /// <summary>Fetches the wallet balance for the current API key.</summary>
        public static async Task<BalanceResult> GetBalance(CancellationToken token = default)
        {
            var Result = new BalanceResult();

            if (!HasKey)
            {
                Result.Error = "no_api_key";
                Result.Message = "No BoneVN API key set.";
                return Result;
            }

            var Request = new RestRequest("/v1/balance", Method.Get).AddHeader("X-API-Key", ApiKey);
            var Response = await Client.ExecuteAsync(Request, token);

            if (!TryParse(Response, out JObject Json))
            {
                Result.Error = "request_failed";
                Result.Message = $"Balance request failed ({(int)Response.StatusCode}): {Response.ErrorMessage ?? Response.Content}";
                return Result;
            }

            if (Json.Value<bool?>("ok") != true)
            {
                Result.Error = Json.Value<string>("error") ?? "unknown_error";
                Result.Message = Json.Value<string>("message") ?? Response.Content;
                return Result;
            }

            Result.Balance = Json.Value<long?>("balance") ?? 0;
            Result.Currency = Json.Value<string>("currency") ?? "VND";
            Result.Ok = true;
            return Result;
        }

        /// <summary>
        /// Runs getcookie for the given accounts (user:pass) and returns the cookies.
        /// Blocks until the order finishes or times out.
        /// </summary>
        public static async Task<OrderResult> GetCookies(IEnumerable<string> accounts, Action<string> progress = null, TimeSpan? timeout = null, CancellationToken token = default)
        {
            var Result = new OrderResult();

            if (!HasKey)
            {
                Result.Error = "no_api_key";
                Result.Message = "No BoneVN API key set.";
                return Result;
            }

            var Accounts = accounts?.Select(a => a?.Trim()).Where(a => !string.IsNullOrEmpty(a)).ToList() ?? new List<string>();

            if (Accounts.Count == 0)
            {
                Result.Error = "no_accounts";
                Result.Message = "No accounts provided.";
                return Result;
            }

            void Report(string s) { try { progress?.Invoke(s); } catch { } }

            // --- Submit -------------------------------------------------------
            Report($"Submitting {Accounts.Count} account(s)...");

            var SubmitRequest = new RestRequest("/v1/orders", Method.Post)
                .AddHeader("X-API-Key", ApiKey)
                .AddHeader("Idempotency-Key", Guid.NewGuid().ToString())
                .AddJsonBody(new { service = "getcookie", accounts = Accounts });

            var SubmitResponse = await Client.ExecuteAsync(SubmitRequest, token);

            if (!TryParse(SubmitResponse, out JObject SubmitJson))
            {
                Result.Error = "request_failed";
                Result.Message = $"Submit failed ({(int)SubmitResponse.StatusCode}): {SubmitResponse.ErrorMessage ?? SubmitResponse.Content}";
                return Result;
            }

            if (SubmitJson.Value<bool?>("ok") != true)
            {
                Result.Error = SubmitJson.Value<string>("error") ?? "unknown_error";
                Result.Message = SubmitJson.Value<string>("message") ?? SubmitResponse.Content;
                Result.OrderId = SubmitJson.Value<string>("order_id");
                return Result;
            }

            Result.OrderId = SubmitJson.Value<string>("order_id");

            if (SubmitJson["skipped"] is JObject Skipped)
                foreach (var Bucket in Skipped)
                    if (Bucket.Value is JArray Names)
                        foreach (var Name in Names.Select(n => n.Value<string>()).Where(n => !string.IsNullOrEmpty(n)))
                            Result.Skipped[Name] = Bucket.Key;

            if (string.IsNullOrEmpty(Result.OrderId))
            {
                Result.Error = "no_order_id";
                Result.Message = "Submit succeeded but no order_id was returned.";
                return Result;
            }

            // --- Poll ---------------------------------------------------------
            var Deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromMinutes(10));
            string Status = "pending";

            while (DateTime.UtcNow < Deadline)
            {
                token.ThrowIfCancellationRequested();

                await Task.Delay(3000, token);

                var StatusRequest = new RestRequest($"/v1/orders/{Result.OrderId}", Method.Get).AddHeader("X-API-Key", ApiKey);
                var StatusResponse = await Client.ExecuteAsync(StatusRequest, token);

                if (!TryParse(StatusResponse, out JObject StatusJson) || !(StatusJson["order"] is JObject Order))
                    continue;

                Status = Order.Value<string>("status") ?? Status;

                int Processed = Order.Value<int?>("processed") ?? 0;
                int Total = Order.Value<int?>("total") ?? Accounts.Count;
                Report($"Order {Status}: {Processed}/{Total}");

                if (Status == "completed" || Status == "failed")
                {
                    // charged_amount is null until billing settles; fall back to cost.
                    Result.ChargedAmount = Order.Value<long?>("charged_amount") ?? Order.Value<long?>("cost") ?? 0;
                    Result.BillableCount = Order.Value<int?>("billable_count") ?? 0;
                    break;
                }
            }

            if (Status != "completed" && Status != "failed")
            {
                Result.Error = "timeout";
                Result.Message = $"Order {Result.OrderId} did not finish in time (last status: {Status}).";
                return Result;
            }

            // --- Results ------------------------------------------------------
            Report("Downloading results...");

            var ResultsRequest = new RestRequest($"/v1/orders/{Result.OrderId}/results", Method.Get).AddHeader("X-API-Key", ApiKey);
            var ResultsResponse = await Client.ExecuteAsync(ResultsRequest, token);

            if (!TryParse(ResultsResponse, out JObject ResultsJson) || !(ResultsJson["items"] is JArray Items))
            {
                Result.Error = "results_failed";
                Result.Message = $"Could not download results for {Result.OrderId}.";
                return Result;
            }

            // Per-account charge: the order total is split evenly across billed accounts
            // (getcookie is a flat per-account price). billable=true marks who was charged.
            long BilledSoFar = 0;
            var BilledAccounts = new List<string>();

            foreach (var Item in Items.OfType<JObject>())
            {
                string Account = Item.Value<string>("account");
                string Category = Item.Value<string>("category");
                string Type = Item.Value<string>("result_type");

                if (string.IsNullOrEmpty(Account)) continue;

                string Cookie = ExtractCookie(Item["results"]);

                if (!string.IsNullOrEmpty(Cookie))
                    Result.Cookies[Account] = Cookie;
                else
                    Result.Failed[Account] = Type ?? Category ?? "failed";

                if (Item.Value<bool?>("billable") == true)
                    BilledAccounts.Add(Account);
            }

            // Prefer the order's own billable_count; otherwise count the flagged rows.
            int Billed = Result.BillableCount > 0 ? Result.BillableCount : BilledAccounts.Count;
            if (Billed > 0 && Result.ChargedAmount > 0)
            {
                long Unit = Result.ChargedAmount / Billed;
                foreach (var Account in BilledAccounts)
                {
                    Result.Charged[Account] = Unit;
                    BilledSoFar += Unit;
                }

                // Hand any rounding remainder to the first billed account so the parts sum to the total.
                long Remainder = Result.ChargedAmount - BilledSoFar;
                if (Remainder != 0 && BilledAccounts.Count > 0)
                    Result.Charged[BilledAccounts[0]] += Remainder;
            }

            Result.Ok = true;
            Report($"Done: {Result.Cookies.Count} cookie(s), {Result.Failed.Count} failed.");

            return Result;
        }

        /// <summary>Pulls the .ROBLOSECURITY cookie out of a result "results" token (string or object), trimming whitespace that would corrupt the cookie header.</summary>
        private static string ExtractCookie(JToken results)
        {
            if (results == null || results.Type == JTokenType.Null) return null;

            string Raw = null;

            if (results.Type == JTokenType.String)
                Raw = results.Value<string>();
            else if (results is JObject Obj)
                foreach (var Key in new[] { "cookie", "cookies", ".ROBLOSECURITY", "roblosecurity", "security_token", "securitytoken", "token", "value" })
                    if (Obj[Key]?.Type == JTokenType.String) { Raw = Obj.Value<string>(Key); break; }

            if (string.IsNullOrWhiteSpace(Raw)) return null;

            Raw = Raw.Trim();

            int Marker = Raw.IndexOf("_|WARNING", StringComparison.Ordinal);
            if (Marker > 0) Raw = Raw.Substring(Marker);

            return Raw;
        }

        private static bool TryParse(RestResponse response, out JObject json)
        {
            json = null;

            if (response == null || string.IsNullOrEmpty(response.Content)) return false;

            try { json = JObject.Parse(response.Content); return true; }
            catch (JsonException) { return false; }
        }
    }
}
