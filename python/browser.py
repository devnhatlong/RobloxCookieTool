"""Open a Chromium window already logged in to Roblox by injecting the
.ROBLOSECURITY cookie — the Python/Playwright equivalent of CookieBrowser.cs.

Playwright's sync API keeps the browser alive only while the `sync_playwright()`
context is open, so `open_cookie_browser` BLOCKS until the window is closed.
Call it from a dedicated background thread (see app.py).
"""
from __future__ import annotations

import subprocess
import sys
import time
from typing import Callable

from playwright.sync_api import Error as PWError
from playwright.sync_api import sync_playwright

Progress = Callable[[str], None]

USER_AGENT = (
    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
    "(KHTML, like Gecko) Chrome/111.0.0.0 Safari/537.36"
)


def _report(progress: Progress | None, msg: str) -> None:
    if progress:
        try:
            progress(msg)
        except Exception:
            pass


def ensure_chromium(progress: Progress | None = None) -> None:
    """Download the Playwright Chromium build if it is missing (first run only)."""
    _report(progress, "Ensuring Chromium is installed (first run downloads it)...")
    try:
        subprocess.run(
            [sys.executable, "-m", "playwright", "install", "chromium"],
            check=True,
            capture_output=True,
            text=True,
        )
    except (subprocess.CalledProcessError, FileNotFoundError) as ex:
        # Non-fatal: launch below will surface a clear error if it is truly missing.
        _report(progress, f"Chromium install step skipped ({ex}).")


def _dismiss_cookie_banner(page, progress: Progress | None) -> None:
    """Best-effort: click 'Decline All' on the Roblox cookie-consent banner."""
    try:
        sel = ".cookie-btn-float button.btn-secondary-lg"
        page.wait_for_selector(sel, timeout=8000, state="visible")
        page.click(sel)
        _report(progress, "Dismissed cookie banner (Decline All).")
    except PWError:
        pass


def _logout_other_sessions(page, progress: Progress | None) -> None:
    """Best-effort: click 'Log Out of All Other Sessions' and confirm."""
    try:
        page.wait_for_function(
            "(t) => Array.from(document.querySelectorAll('button'))"
            ".some(b => b.textContent && b.textContent.trim().includes(t))",
            arg="Log Out of All Other Sessions",
            timeout=10000,
        )
        page.evaluate(
            "(t) => { const b = Array.from(document.querySelectorAll('button'))"
            ".find(x => x.textContent && x.textContent.trim().includes(t)); if (b) b.click(); }",
            "Log Out of All Other Sessions",
        )
        _report(progress, "Clicked 'Log Out of All Other Sessions'.")

        # Confirmation dialog: match EXACTLY "Log Out" so we don't re-hit the
        # longer button (which also contains "Log Out").
        page.wait_for_function(
            "(t) => Array.from(document.querySelectorAll('button'))"
            ".some(b => b.textContent && b.textContent.trim() === t)",
            arg="Log Out",
            timeout=8000,
        )
        page.evaluate(
            "(t) => { const b = Array.from(document.querySelectorAll('button'))"
            ".find(x => x.textContent && x.textContent.trim() === t); if (b) b.click(); }",
            "Log Out",
        )
        _report(progress, "Confirmed log out of all other sessions.")
    except PWError:
        pass


def open_cookie_browser(
    security_token: str,
    url: str = "https://www.roblox.com/home",
    progress: Progress | None = None,
    on_ready: Callable[[], None] | None = None,
    should_close: Callable[[], bool] | None = None,
) -> None:
    """Launch Chromium, inject the cookie, open Roblox (logged in), and block
    until the window is closed. Run this in its own thread.

    on_ready: called once the page is open.
    should_close: polled; return True to close the browser programmatically.
    """
    if not security_token or not security_token.strip():
        raise ValueError("Empty cookie.")

    ensure_chromium(progress)
    _report(progress, "Launching browser...")

    with sync_playwright() as p:
        try:
            browser = p.chromium.launch(
                headless=False,
                args=[
                    "--disable-web-security",
                    "--disable-blink-features=AutomationControlled",  # light anti-automation hint
                    "--window-size=880,740",
                ],
            )
        except PWError as ex:
            raise RuntimeError(
                "Could not launch Chromium. Run:  python -m playwright install chromium\n"
                f"Details: {ex}"
            ) from ex

        context = browser.new_context(user_agent=USER_AGENT, ignore_https_errors=True)

        # Set the cookie BEFORE navigating, so the first roblox.com load is authenticated.
        context.add_cookies([{
            "name": ".ROBLOSECURITY",
            "value": security_token,
            "domain": ".roblox.com",
            "path": "/",
            "httpOnly": True,
            "secure": True,
            "expires": time.time() + 365 * 24 * 3600,
        }])

        page = context.new_page()

        _report(progress, "Opening Roblox...")
        try:
            page.goto(url, referer="https://google.com/", timeout=300000)
        except PWError:
            pass  # navigation timeouts are non-fatal; the window stays open

        _dismiss_cookie_banner(page, progress)
        _logout_other_sessions(page, progress)

        _report(progress, "Browser opened.")
        if on_ready:
            try:
                on_ready()
            except Exception:
                pass

        # Keep the sync_playwright context alive until the user (or caller) closes it.
        while browser.is_connected():
            if should_close and should_close():
                browser.close()
                break
            time.sleep(0.5)
