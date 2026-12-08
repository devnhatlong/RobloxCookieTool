# Roblox Cookie Tool — bản Python

Port của tool WinForms (C#) sang Python. Luồng giữ nguyên:

1. **Lưu API key** BoneVN
2. **Nạp danh sách** `user:pass`
3. **Get cookie** `.ROBLOSECURITY` qua API `api.bonevn.net` (submit → poll → tải kết quả)
4. **Mở Chromium** đã đăng nhập sẵn bằng cookie

| File | Vai trò | Tương ứng C# |
|---|---|---|
| `app.py` | GUI tkinter + điều phối | `MainForm.cs` |
| `bonevn_api.py` | Client API BoneVN | `BoneVNAPI.cs` |
| `browser.py` | Mở Chromium + bơm cookie (Playwright) | `CookieBrowser.cs` |
| `config.py` | Lưu `settings.ini` cạnh script | `Settings.cs` |
| `models.py` | `CookieAccount` | `CookieAccount.cs` |

## Cài đặt

```powershell
cd d:\Project\RobloxVNCookieTool\python
python -m venv .venv
.venv\Scripts\Activate.ps1
pip install -r requirements.txt
python -m playwright install chromium   # tải Chromium (lần đầu, ~150MB)
```

> `app.py` cũng tự chạy lệnh `playwright install chromium` ở lần mở browser đầu tiên
> nếu chưa có, nhưng cài trước sẽ nhanh hơn.

## Chạy

```powershell
python app.py
```

1. Dán API key vào ô **API Key** → **Save Key** (lưu `settings.ini`).
2. Nhập accounts, mỗi dòng `user:pass` — hoặc **Import File...**.
3. **Get Cookies** → chờ; trạng thái hiện ở thanh dưới, kết quả vào bảng.
4. Chọn 1 account có cookie → **Open Browser (Cookie Login)**.
   - **Copy Cookie** chép `.ROBLOSECURITY`; **Export...** lưu `username:cookie`.
   - **Load Cookies...** nạp lại file cookie đã lưu (không gọi API, không tốn phí).

## Khác biệt so với bản C#

- **Playwright** thay cho PuppeteerSharp. Không có StealthPlugin; chỉ thêm cờ
  `--disable-blink-features=AutomationControlled` và User-Agent thật. Nếu cần ẩn danh
  mạnh hơn, cài thêm `playwright-stealth`.
- Mỗi cửa sổ browser chạy trong **thread riêng** và block tới khi bạn đóng (do Playwright
  sync đóng browser khi thoát context). Mở nhiều account = nhiều thread.
- API, số dư, và get cookie chạy trong thread nền; UI cập nhật qua `root.after`
  (tương đương `BeginInvoke` của WinForms).

## Lưu ý

- API key lưu **plaintext** trong `settings.ini`, chỉ gửi tới `api.bonevn.net`.
- Dùng với các tài khoản bạn sở hữu. Cookie `.ROBLOSECURITY` là bí mật đăng nhập — giữ kín.
