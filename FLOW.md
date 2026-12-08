# Luồng hoạt động + giải thích code chi tiết

Tài liệu giải thích **code chạy như thế nào** qua 4 bước:

1. Lấy / lưu API key
2. Nạp danh sách tài khoản (`user:pass`)
3. Chờ get cookie (`.ROBLOSECURITY`) qua API BoneVN
4. Mở Chromium đăng nhập sẵn bằng cookie

```
[API Key] ──save──> settings.ini
                         │
[user:pass list] ────────┤
                         ▼
                 BoneVNAPI.GetCookies()      ← submit → poll (chờ) → tải kết quả
                         │
                         ▼
                 CookieAccount.Cookie
                         │
                         ▼
                 CookieBrowser.Open()        ← tải Chromium → set cookie → vào Roblox
```

---

## Bước 1 — Lấy / lưu API key

### 1.1 Lưu key khi bấm nút

[MainForm.cs:66](MainForm.cs#L66)

```csharp
private void SaveKeyButton_Click(object sender, EventArgs e)
{
    Settings.ApiKey = ApiKeyBox.Text.Trim();   // (a) trim rồi ghi xuống settings.ini
    SetStatus("API key saved.");

    if (BoneVNAPI.HasKey) _ = RefreshBalance(); // (b) có key thì hỏi số dư ví
    else SetBalanceText("Balance: —");
}
```

- **(a)** `Settings.ApiKey = ...` là property setter, mỗi lần gán là ghi ngay ra file.
- **(b)** `_ = RefreshBalance()` — gọi async nhưng không `await` (fire-and-forget),
  dùng `_ =` để trình biên dịch khỏi cảnh báo "chưa await Task".

### 1.2 Key được lưu ở đâu

[Settings.cs:10](Settings.cs#L10) — một file `key=value` cạnh exe:

```csharp
private static readonly string Path =
    System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.ini");

public static string ApiKey
{
    get => Get("ApiKey");
    set => Set("ApiKey", value);   // Set() gọi Save() → ghi lại cả file
}

public static void Set(string key, string value)
{
    Values[key] = value ?? string.Empty;   // cập nhật dictionary trong RAM
    Save();                                 // rồi flush toàn bộ ra đĩa
}
```

Constructor tĩnh `static Settings() => Load();` nạp file một lần khi class được dùng
lần đầu, nên lúc mở form key đã sẵn trong bộ nhớ.

### 1.3 Key được dùng thế nào

[BoneVNAPI.cs:25](BoneVNAPI.cs#L25) — mọi request đính key vào header `X-API-Key`:

```csharp
public static string ApiKey => Settings.ApiKey;
public static bool   HasKey => !string.IsNullOrWhiteSpace(ApiKey);
// ...
var Request = new RestRequest("/v1/balance", Method.Get)
    .AddHeader("X-API-Key", ApiKey);
```

`HasKey` là cổng chặn: nếu rỗng thì bước 3 không chạy mà hiện cảnh báo.

> ⚠️ Key lưu **plaintext** trong `settings.ini`, chỉ gửi tới `api.bonevn.net`, không log ra ngoài.

---

## Bước 2 — Nạp danh sách tài khoản

### 2.1 Tách từng dòng `user:pass`

Khi bấm **Get Cookies**, [MainForm.cs:174](MainForm.cs#L174) đọc từng dòng của ô nhập:

```csharp
foreach (string Raw in InputBox.Lines)
{
    string Line = Raw.Trim();
    if (!Line.Contains(":")) continue;        // (a) bỏ dòng không có dấu ':'

    Accounts.Add(new CookieAccount
    {
        Username = Line.Substring(0, Line.IndexOf(':')),   // (b) phần trước ':' đầu tiên
        Password = Line.Substring(Line.IndexOf(':') + 1),  // (c) tất cả phần còn lại
        Status   = "pending"
    });
}
```

- **(b)/(c)** chỉ tách ở dấu `:` **đầu tiên** → mật khẩu được phép chứa `:`.
- `CookieAccount` là object giữ trạng thái xuyên suốt ([CookieAccount.cs:3](CookieAccount.cs#L3)):

```csharp
public class CookieAccount
{
    public string Username;
    public string Password;
    public string Cookie;              // điền ở bước 3
    public string Status;
    public long   Cost;                // phí VND
    public bool   HasCookie => !string.IsNullOrEmpty(Cookie);  // cổng cho bước 4
}
```

### 2.2 Hiện danh sách lên UI ngay (trước khi gọi API)

[MainForm.cs:196](MainForm.cs#L196) — mỗi account là một `ListViewItem`, và quan trọng
là **`Tag = Acc`** để sau này map kết quả về đúng object:

```csharp
foreach (var Acc in Accounts)
{
    var Item = new ListViewItem(Acc.Username) { Tag = Acc };  // giữ tham chiếu account
    Item.SubItems.Add(Acc.Status);  // cột Status = "pending"
    Item.SubItems.Add("—");         // cột Cost
    ResultsList.Items.Add(Item);
}
```

Import file (`ImportButton_Click`, [MainForm.cs:75](MainForm.cs#L75)) chỉ đơn giản nối
nội dung `.txt` vào ô nhập — vẫn đi qua bước tách ở trên.

---

## Bước 3 — Chờ get cookie (quan trọng nhất)

Hàm [BoneVNAPI.cs:98](BoneVNAPI.cs#L98) `GetCookies(...)` là nơi **chờ**: nó không trả về
cho tới khi order xong hoặc hết giờ. Gồm 3 pha.

### 3.1 Chuẩn bị + chặn đầu vào

```csharp
if (!HasKey) { Result.Error = "no_api_key"; return Result; }   // chưa có key

var Accounts = accounts?.Select(a => a?.Trim())
                        .Where(a => !string.IsNullOrEmpty(a))
                        .ToList() ?? new List<string>();         // lọc dòng rỗng

if (Accounts.Count == 0) { Result.Error = "no_accounts"; return Result; }

void Report(string s) { try { progress?.Invoke(s); } catch { } } // đẩy tiến độ lên UI
```

`Report(...)` bọc callback trong try/catch để lỗi cập nhật UI không làm sập cả order.

### 3.2 Pha SUBMIT — tạo order

[BoneVNAPI.cs:123](BoneVNAPI.cs#L123)

```csharp
var SubmitRequest = new RestRequest("/v1/orders", Method.Post)
    .AddHeader("X-API-Key", ApiKey)
    .AddHeader("Idempotency-Key", Guid.NewGuid().ToString())  // (a) chống tạo trùng order
    .AddJsonBody(new { service = "getcookie", accounts = Accounts });

var SubmitResponse = await Client.ExecuteAsync(SubmitRequest, token);

if (!TryParse(SubmitResponse, out JObject SubmitJson)) { /* request_failed */ }
if (SubmitJson.Value<bool?>("ok") != true)            { /* lỗi từ server */ }

Result.OrderId = SubmitJson.Value<string>("order_id");   // (b) ID để poll
```

- **(a)** Idempotency-Key: nếu lỡ gửi lại, server nhận ra và không tạo order mới (không bị tính phí 2 lần).
- **(b)** Lấy `order_id`; nếu không có thì dừng với lỗi `no_order_id`.

Account bị server bỏ qua được gom vào `Result.Skipped` ([BoneVNAPI.cs:147](BoneVNAPI.cs#L147)).

### 3.3 Pha POLL — vòng lặp chờ (đây là "chờ get cookie")

[BoneVNAPI.cs:161](BoneVNAPI.cs#L161)

```csharp
var Deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromMinutes(10)); // hạn 10 phút
string Status = "pending";

while (DateTime.UtcNow < Deadline)
{
    token.ThrowIfCancellationRequested();   // (a) cho phép hủy giữa chừng
    await Task.Delay(3000, token);          // (b) nghỉ 3s giữa mỗi lần hỏi

    var StatusRequest = new RestRequest($"/v1/orders/{Result.OrderId}", Method.Get)
        .AddHeader("X-API-Key", ApiKey);
    var StatusResponse = await Client.ExecuteAsync(StatusRequest, token);

    if (!TryParse(StatusResponse, out JObject StatusJson)
        || !(StatusJson["order"] is JObject Order)) continue;  // (c) lỗi tạm → thử lại

    Status = Order.Value<string>("status") ?? Status;

    int Processed = Order.Value<int?>("processed") ?? 0;
    int Total     = Order.Value<int?>("total") ?? Accounts.Count;
    Report($"Order {Status}: {Processed}/{Total}");           // (d) đẩy "3/5" lên UI

    if (Status == "completed" || Status == "failed")
    {
        Result.ChargedAmount = Order.Value<long?>("charged_amount")
                            ?? Order.Value<long?>("cost") ?? 0;
        Result.BillableCount = Order.Value<int?>("billable_count") ?? 0;
        break;                                                 // (e) xong → thoát vòng
    }
}

if (Status != "completed" && Status != "failed")
{ Result.Error = "timeout"; return Result; }                   // (f) quá 10 phút
```

- **(a)** Dùng `CancellationToken` để có thể bấm dừng.
- **(b)** `await Task.Delay` không block UI thread — vẫn render được.
- **(c)** JSON hỏng hay thiếu `order` thì `continue` (coi như trục trặc mạng tạm thời).
- **(e)** Chỉ thoát khi `completed`/`failed`; nếu không bao giờ xong thì **(f)** timeout.

### 3.4 Pha RESULTS — tải cookie về

[BoneVNAPI.cs:201](BoneVNAPI.cs#L201)

```csharp
var ResultsRequest = new RestRequest($"/v1/orders/{Result.OrderId}/results", Method.Get)
    .AddHeader("X-API-Key", ApiKey);
var ResultsResponse = await Client.ExecuteAsync(ResultsRequest, token);

foreach (var Item in Items.OfType<JObject>())
{
    string Account = Item.Value<string>("account");
    string Cookie  = ExtractCookie(Item["results"]);   // (a) bóc cookie ra

    if (!string.IsNullOrEmpty(Cookie)) Result.Cookies[Account] = Cookie;
    else                               Result.Failed[Account]  = Type ?? Category ?? "failed";

    if (Item.Value<bool?>("billable") == true) BilledAccounts.Add(Account); // (b) ai bị tính phí
}
```

**(a)** `ExtractCookie` ([BoneVNAPI.cs:259](BoneVNAPI.cs#L259)) xử lý cả khi `results` là
string hoặc object, rồi cắt từ mốc `_|WARNING` (phần đầu cookie Roblox):

```csharp
int Marker = Raw.IndexOf("_|WARNING", StringComparison.Ordinal);
if (Marker > 0) Raw = Raw.Substring(Marker);   // bỏ rác phía trước, giữ cookie sạch
return Raw;
```

**(b)** Phí order chia đều cho các account `billable` ([BoneVNAPI.cs:236](BoneVNAPI.cs#L236)),
phần dư cộng vào account đầu tiên để tổng khớp.

### 3.5 UI nhận kết quả — map về đúng account

[MainForm.cs:208](MainForm.cs#L208) — mấu chốt là API có thể echo `account` dưới dạng
`user:pass` **hoặc** chỉ `username`, nên hàm `Lookup` thử cả hai key:

```csharp
var Result = await BoneVNAPI.GetCookies(Lines, progress: SetStatus);   // ← chờ ở đây

foreach (ListViewItem Item in ResultsList.Items)
{
    var Acc   = (CookieAccount)Item.Tag;            // lấy lại account nhờ Tag (bước 2.2)
    string Combo = $"{Acc.Username}:{Acc.Password}";
    string Cookie = Lookup(Result.Cookies, Combo, Acc.Username);  // thử "user:pass" rồi "user"

    if (!string.IsNullOrEmpty(Cookie)) { Acc.Cookie = Cookie; Acc.Status = "OK"; }
    else { /* gán lý do: Failed / skipped / no cookie */ }

    Acc.Cost = LookupCost(Result.Charged, Combo, Acc.Username);
    Item.SubItems[1].Text = Acc.Status;                          // cập nhật cột Status
    Item.SubItems[2].Text = Acc.Cost > 0 ? Vnd(Acc.Cost) : "0₫"; // cột Cost
}
_ = RefreshBalance();   // số dư vừa bị trừ → làm mới
```

`SetStatus` dùng `InvokeRequired`/`BeginInvoke` ([MainForm.cs:49](MainForm.cs#L49)) để cập
nhật label an toàn từ thread khác (callback `progress` chạy ngoài UI thread).

---

## Bước 4 — Mở Chromium đăng nhập sẵn

### 4.1 Nút Open Browser — kiểm tra điều kiện

[MainForm.cs:274](MainForm.cs#L274)

```csharp
var Acc = SelectedAccount();
if (Acc == null)       { /* chưa chọn account */ return; }
if (!Acc.HasCookie)    { /* account chưa có cookie */ return; }   // cổng HasCookie

var Session = await CookieBrowser.Open(
    Acc.Cookie,
    url: "https://www.roblox.com/my/account#!/security",  // mở thẳng trang bảo mật
    progress: SetStatus,
    downloadPercent: SetDownloadProgress);                // % tải Chromium

var Automation = new AutomationForm(Session, Acc.Username); // cửa sổ điều khiển
Automation.Show(this);
```

### 4.2 Tải Chromium lần đầu

[CookieBrowser.cs:26](CookieBrowser.cs#L26) — chỉ tải nếu máy chưa có bản nào:

```csharp
public static async Task EnsureChromium(Action<string> progress = null, Action<int> downloadPercent = null)
{
    if (Fetcher.LocalRevisions().Any()) return;    // đã có → bỏ qua

    // đăng ký event báo % rồi tải ~150MB
    Fetcher.DownloadProgressChanged += Handler;
    try { await Fetcher.DownloadAsync(BrowserFetcher.DefaultChromiumRevision); }
    finally { Fetcher.DownloadProgressChanged -= Handler; downloadPercent?.Invoke(-1); }
}
```

`downloadPercent?.Invoke(-1)` ở `finally` để UI **ẩn** thanh tiến độ khi xong
([MainForm.cs:60](MainForm.cs#L60): `percent < 0 → Visible = false`).

### 4.3 Mở trình duyệt + bơm cookie

[CookieBrowser.cs:61](CookieBrowser.cs#L61) — đây là kỹ thuật "cookie login":

```csharp
var Options = new LaunchOptions
{
    Headless = false,                 // (a) mở cửa sổ thật để người dùng thấy
    DefaultViewport = null,
    IgnoreHTTPSErrors = true,
    Args = new[] { "--disable-web-security", "--window-size=880,740" }
};

// (b) StealthPlugin giảm dấu hiệu "trình duyệt tự động"
var Browser = (Browser)await new PuppeteerExtra().Use(new StealthPlugin()).LaunchAsync(Options);
var Page    = (Page)(await Browser.PagesAsync())[0];

await Page.SetUserAgentAsync("Mozilla/5.0 ... Chrome/111.0.0.0 ...");  // (c) UA thật

await Page.SetCookieAsync(new CookieParam     // (d) bơm cookie đăng nhập
{
    Name     = ".ROBLOSECURITY",
    Domain   = ".roblox.com",
    Expires  = (DateTime.Now.AddYears(1) - DateTime.MinValue).TotalSeconds,
    HttpOnly = true,
    Secure   = true,
    Url      = "https://roblox.com",
    Value    = securityToken          // ← cookie lấy ở bước 3
});

try { await Page.GoToAsync(url, new NavigationOptions { Referer = "https://google.com/", Timeout = 300000 }); }
catch { /* (e) navigation timeout không fatal — cửa sổ vẫn mở */ }
```

- **(d)** Đặt cookie `.ROBLOSECURITY` **trước** khi điều hướng → khi vào roblox.com là đã đăng nhập.
- **(e)** Bọc `GoToAsync` trong try/catch: mạng chậm cũng không đóng mất cửa sổ.

### 4.4 Tự dọn dẹp (best-effort)

[CookieBrowser.cs:99](CookieBrowser.cs#L99) — tự bấm 2 thứ, có lỗi cũng bỏ qua:

```csharp
// 1) Decline All trên banner cookie — nút secondary (không phải nút Accept)
await Page.WaitForSelectorAsync(".cookie-btn-float button.btn-secondary-lg", ...);
await Page.ClickAsync(".cookie-btn-float button.btn-secondary-lg");

// 2) "Log Out of All Other Sessions" — nút không có id ổn định nên dò theo text
await Page.EvaluateFunctionAsync(
    "(t) => { const b = Array.from(document.querySelectorAll('button'))" +
    "          .find(x => x.textContent.trim().includes(t)); if (b) b.click(); }",
    "Log Out of All Other Sessions");
```

Phần xác nhận so khớp text **chính xác** `=== "Log Out"` để không bấm nhầm lại nút
"Log Out of All Other Sessions" (vì nó cũng chứa chữ "Log Out").

Cuối cùng trả về `BrowserSession { Browser, Page }` và **không đóng** để `AutomationForm`
tự động hóa tiếp.

---

## Tóm tắt cổng chuyển bước

| Chuyển sang | Điều kiện trong code |
|---|---|
| Bước 3 (get cookie) | `BoneVNAPI.HasKey == true` **và** ≥1 dòng có `:` |
| Bước 4 (mở browser) | `Acc != null` **và** `Acc.HasCookie == true` |
| Thoát vòng poll | `status == "completed"` hoặc `"failed"`, nếu không → timeout 10 phút |

Mỗi lỗi đều hiện `MessageBox` và giữ nguyên danh sách hiện có, không làm mất dữ liệu đã lấy.
