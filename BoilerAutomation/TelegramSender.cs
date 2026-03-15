using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace BoilerAutomation
{
    public static class TelegramSender
    {
        private static readonly HttpClient _http = new();
        private static DateTime _lastSent = DateTime.MinValue;
        private const int CooldownMinutes = 3; // не чаще раза в 3 мин

        public static bool IsConfigured =>
            TelegramConfig.BotToken != "8483360512:AAF-VsO3cLVWIoH_vFKStINwcbPdQ4OXuUo" &&
            TelegramConfig.ChatId   != "815313919";

        public static async Task<bool> SendAsync(string text, bool ignoreCooldown = false)
        {
            if (!IsConfigured) return false;
            if (!ignoreCooldown && (DateTime.Now - _lastSent).TotalMinutes < CooldownMinutes)
                return false;

            try
            {
                string escaped = text
                    .Replace("\\", "\\\\")
                    .Replace("\"", "\\\"")
                    .Replace("\r\n", "\\n")
                    .Replace("\n", "\\n");

                string url  = $"https://api.telegram.org/bot{TelegramConfig.BotToken}/sendMessage";
                string body = $"{{\"chat_id\":\"{TelegramConfig.ChatId}\",\"text\":\"{escaped}\"}}";

                var resp = await _http.PostAsync(url,
                    new StringContent(body, Encoding.UTF8, "application/json"));

                if (resp.IsSuccessStatusCode) _lastSent = DateTime.Now;
                return resp.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }
}
