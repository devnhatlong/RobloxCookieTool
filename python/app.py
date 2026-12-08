"""Roblox Cookie Tool — tkinter GUI (Python port of MainForm.cs).

Flow: save API key -> enter user:pass accounts -> Get Cookies (BoneVN) ->
Open Browser (cookie login via Playwright).
"""
from __future__ import annotations

import threading
import tkinter as tk
from tkinter import filedialog, messagebox, ttk

import bonevn_api
import browser
import config
from models import CookieAccount


def vnd(amount: int) -> str:
    """Format a VND amount, e.g. 170800 -> '170.800₫' (dot thousands separator)."""
    return f"{amount:,}".replace(",", ".") + "₫"


def parse_combo(line: str) -> CookieAccount | None:
    """Split a 'user:pass' line at the FIRST ':' (password may contain ':')."""
    line = line.strip()
    if ":" not in line:
        return None
    i = line.index(":")
    return CookieAccount(username=line[:i], password=line[i + 1:], status="pending")


def parse_cookie_file(lines) -> list[CookieAccount]:
    """Parse 'user:pass:cookie' / 'user:cookie' lines with the cookie already present."""
    out: list[CookieAccount] = []
    for raw in lines:
        line = (raw or "").strip()
        if not line:
            continue

        marker = line.find("_|WARNING")
        if marker > 0:
            cookie = line[marker:].strip()
            prefix = line[:marker].split(":")
            username = prefix[0].strip() if prefix else ""
            password = prefix[1] if len(prefix) > 1 else ""
        else:
            if ":" not in line:
                continue
            i = line.index(":")
            username, password, cookie = line[:i].strip(), "", line[i + 1:].strip()

        if username and cookie:
            out.append(CookieAccount(username=username, password=password,
                                     cookie=cookie, status="OK (file)"))
    return out


def lookup(d: dict, combo: str, username: str):
    """Results echo 'account' as either 'user:pass' or just 'user' — try both."""
    if not d:
        return None
    if combo in d:
        return d[combo]
    return d.get(username)


class App:
    def __init__(self, root: tk.Tk) -> None:
        self.root = root
        root.title("Roblox Cookie Tool (Python)")
        root.geometry("760x620")

        self._browser_threads: list[threading.Thread] = []
        self._acc_list: list[CookieAccount] = []
        self._build_ui()

        self.api_key_var.set(config.get_api_key())
        if bonevn_api.has_key():
            self._refresh_balance()

    # ---- UI ---------------------------------------------------------------
    def _build_ui(self) -> None:
        pad = {"padx": 6, "pady": 4}

        top = ttk.Frame(self.root)
        top.pack(fill="x", **pad)
        ttk.Label(top, text="API Key:").pack(side="left")
        self.api_key_var = tk.StringVar()
        ttk.Entry(top, textvariable=self.api_key_var, show="•", width=48).pack(
            side="left", fill="x", expand=True, padx=6)
        ttk.Button(top, text="Save Key", command=self._save_key).pack(side="left")
        self.balance_var = tk.StringVar(value="Balance: —")
        ttk.Label(top, textvariable=self.balance_var).pack(side="left", padx=8)

        ttk.Label(self.root, text="Accounts (one user:pass per line):").pack(anchor="w", padx=6)
        self.input_box = tk.Text(self.root, height=8)
        self.input_box.pack(fill="x", **pad)

        actions = ttk.Frame(self.root)
        actions.pack(fill="x", **pad)
        ttk.Button(actions, text="Import File...", command=self._import_file).pack(side="left")
        ttk.Button(actions, text="Load Cookies...", command=self._load_cookies).pack(side="left", padx=4)
        self.get_btn = ttk.Button(actions, text="Get Cookies", command=self._get_cookies)
        self.get_btn.pack(side="left", padx=4)

        cols = ("username", "status", "cost")
        self.tree = ttk.Treeview(self.root, columns=cols, show="headings", height=12)
        for c, w in zip(cols, (300, 260, 120)):
            self.tree.heading(c, text=c.capitalize())
            self.tree.column(c, width=w, anchor="w")
        self.tree.pack(fill="both", expand=True, **pad)

        bottom = ttk.Frame(self.root)
        bottom.pack(fill="x", **pad)
        ttk.Button(bottom, text="Open Browser (Cookie Login)",
                   command=self._open_browser).pack(side="left")
        ttk.Button(bottom, text="Copy Cookie", command=self._copy_cookie).pack(side="left", padx=4)
        ttk.Button(bottom, text="Export...", command=self._export).pack(side="left")

        self.status_var = tk.StringVar(value="Ready.")
        ttk.Label(self.root, textvariable=self.status_var, relief="sunken",
                  anchor="w").pack(fill="x", side="bottom")

    # ---- helpers (marshal onto the UI thread) -----------------------------
    def _set_status(self, text: str) -> None:
        self.root.after(0, lambda: self.status_var.set(text))

    def _set_balance(self, text: str) -> None:
        self.root.after(0, lambda: self.balance_var.set(text))

    # ---- step 1: API key --------------------------------------------------
    def _save_key(self) -> None:
        config.set_api_key(self.api_key_var.get().strip())
        self._set_status("API key saved.")
        if bonevn_api.has_key():
            self._refresh_balance()
        else:
            self._set_balance("Balance: —")

    def _refresh_balance(self) -> None:
        self._set_balance("Balance: …")

        def work():
            try:
                r = bonevn_api.get_balance()
                self._set_balance(f"Balance: {vnd(r.balance)}" if r.ok
                                  else f"Balance: error ({r.error})")
            except Exception:
                self._set_balance("Balance: error")

        threading.Thread(target=work, daemon=True).start()

    # ---- step 2: load accounts -------------------------------------------
    def _import_file(self) -> None:
        path = filedialog.askopenfilename(
            title="Import user:pass file",
            filetypes=[("Text files", "*.txt"), ("All files", "*.*")])
        if not path:
            return
        try:
            with open(path, "r", encoding="utf-8", errors="replace") as f:
                content = f.read()
            if self.input_box.get("1.0", "end-1c") and not content.startswith("\n"):
                self.input_box.insert("end", "\n")
            self.input_box.insert("end", content)
            self._set_status(f"Imported {path}")
        except OSError as ex:
            messagebox.showerror("Import", f"Could not read file:\n{ex}")

    def _load_cookies(self) -> None:
        path = filedialog.askopenfilename(
            title="Load cookies file",
            filetypes=[("Text files", "*.txt"), ("All files", "*.*")])
        if not path:
            return
        try:
            with open(path, "r", encoding="utf-8", errors="replace") as f:
                accounts = parse_cookie_file(f.readlines())
        except OSError as ex:
            messagebox.showerror("Load Cookies", f"Could not read file:\n{ex}")
            return

        if not accounts:
            messagebox.showwarning(
                "Load Cookies",
                "No cookie lines found. Expected 'user:pass:cookie' with the cookie "
                "starting with _|WARNING:.")
            return

        self._populate(accounts)
        self._set_status(f"Loaded {len(accounts)} cookie(s) from {path} (no charge).")

    def _populate(self, accounts: list[CookieAccount]) -> None:
        self._acc_list = accounts
        self.tree.delete(*self.tree.get_children())
        for acc in accounts:
            cost = vnd(acc.cost) if acc.cost > 0 else "—"
            self.tree.insert("", "end", values=(acc.username, acc.status, cost))

    # ---- step 3: get cookies ---------------------------------------------
    def _get_cookies(self) -> None:
        if not bonevn_api.has_key():
            messagebox.showwarning("No API key",
                                   "Enter your BoneVN API key first, then click Save Key.")
            return

        accounts: list[CookieAccount] = []
        for raw in self.input_box.get("1.0", "end-1c").splitlines():
            acc = parse_combo(raw)
            if acc:
                accounts.append(acc)

        if not accounts:
            messagebox.showwarning("Get Cookies", "No valid user:pass lines entered.")
            return

        self._populate(accounts)
        self._set_busy(True)

        def work():
            try:
                lines = [f"{a.username}:{a.password}" for a in accounts]
                result = bonevn_api.get_cookies(lines, progress=self._set_status)

                if not result.ok:
                    self.root.after(0, lambda: messagebox.showerror(
                        "BoneVN", f"Order failed ({result.error}):\n{result.message}"))
                    return

                for acc in accounts:
                    combo = f"{acc.username}:{acc.password}"
                    cookie = lookup(result.cookies, combo, acc.username)
                    if cookie:
                        acc.cookie, acc.status = cookie, "OK"
                    else:
                        failed = lookup(result.failed, combo, acc.username)
                        skipped = lookup(result.skipped, combo, acc.username)
                        acc.status = failed or (f"skipped:{skipped}" if skipped else "no cookie")
                    acc.cost = lookup(result.charged, combo, acc.username) or 0

                self.root.after(0, lambda: self._populate(accounts))
                ok = sum(1 for a in accounts if a.has_cookie)
                self._set_status(
                    f"Done: {ok}/{len(accounts)} cookies. Charged {vnd(result.charged_amount)}.")
                self._refresh_balance()
            except Exception as ex:
                self.root.after(0, lambda: messagebox.showerror("BoneVN", f"Request error:\n{ex}"))
            finally:
                self.root.after(0, lambda: self._set_busy(False))

        threading.Thread(target=work, daemon=True).start()

    def _set_busy(self, busy: bool) -> None:
        self.get_btn.config(text="Working..." if busy else "Get Cookies",
                            state="disabled" if busy else "normal")

    # ---- step 4: open browser --------------------------------------------
    def _selected(self) -> CookieAccount | None:
        sel = self.tree.selection()
        if not sel:
            return None
        idx = self.tree.index(sel[0])
        return self._acc_list[idx] if 0 <= idx < len(self._acc_list) else None

    def _open_browser(self) -> None:
        acc = self._selected()
        if acc is None:
            messagebox.showinfo("Open Browser", "Select an account in the list first.")
            return
        if not acc.has_cookie:
            messagebox.showinfo("Open Browser",
                                "That account has no cookie yet. Run Get Cookies first.")
            return

        def work():
            try:
                browser.open_cookie_browser(
                    acc.cookie,
                    url="https://www.roblox.com/my/account#!/security",
                    progress=self._set_status,
                )
            except Exception as ex:
                self.root.after(0, lambda: messagebox.showerror(
                    "Open Browser", f"Could not open browser:\n{ex}"))

        t = threading.Thread(target=work, daemon=True)
        self._browser_threads.append(t)
        t.start()

    def _copy_cookie(self) -> None:
        acc = self._selected()
        if acc is None or not acc.has_cookie:
            messagebox.showinfo("Copy Cookie", "Select an account that has a cookie.")
            return
        self.root.clipboard_clear()
        self.root.clipboard_append(acc.cookie)
        self._set_status(f"Cookie for {acc.username} copied.")

    def _export(self) -> None:
        with_cookies = [a for a in getattr(self, "_acc_list", []) if a.has_cookie]
        if not with_cookies:
            messagebox.showinfo("Export", "No cookies to export yet.")
            return
        path = filedialog.asksaveasfilename(
            title="Export cookies", defaultextension=".txt",
            initialfile="cookies.txt", filetypes=[("Text files", "*.txt")])
        if not path:
            return
        try:
            with open(path, "w", encoding="utf-8") as f:
                for a in with_cookies:
                    f.write(f"{a.username}:{a.cookie}\n")
            self._set_status(f"Exported {len(with_cookies)} cookie(s) to {path}")
        except OSError as ex:
            messagebox.showerror("Export", f"Could not write file:\n{ex}")


def main() -> None:
    root = tk.Tk()
    App(root)
    root.mainloop()


if __name__ == "__main__":
    main()
