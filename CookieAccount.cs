namespace RobloxCookieTool
{
    public class CookieAccount
    {
        public string Username;
        public string Password;
        public string Cookie;
        public string Status;

        /// <summary>Amount charged for this account in VND (0 if not billed).</summary>
        public long Cost;

        public bool HasCookie => !string.IsNullOrEmpty(Cookie);
    }
}
