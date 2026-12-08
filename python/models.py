"""Account model — mirrors CookieAccount.cs."""
from __future__ import annotations

from dataclasses import dataclass


@dataclass
class CookieAccount:
    username: str = ""
    password: str = ""
    cookie: str = ""        # filled in during step 3
    status: str = ""
    cost: int = 0           # amount charged in VND (0 if not billed)

    @property
    def has_cookie(self) -> bool:
        return bool(self.cookie)
