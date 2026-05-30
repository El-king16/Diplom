using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

namespace BoilerAutomation
{
    /// <summary>
    /// Отправляет сообщения пользователю ВКонтакте через
    /// метод messages.send (POST) от имени сообщества.
    /// Документация: https://dev.vk.com/method/messages.send
    /// </summary>
    public static class VkSender
    {
        private static readonly HttpClient _http = new();
        private static DateTime _lastSent = DateTime.MinValue;
        private const int CooldownMinutes = 3;

        // Последняя ошибка — для отображения в журнале
        public static string LastError { get; private set; } = "";

        public static bool IsConfigured =>
            !string.IsNullOrWhiteSpace(VkConfig.AccessToken) &&
            !string.IsNullOrWhiteSpace(VkConfig.UserId) &&
            VkConfig.AccessToken != "ВСТАВЬТЕ_ТОКЕН_СООБЩЕСТВА_СЮДА" &&
            VkConfig.UserId      != "ВСТАВЬТЕ_USER_ID_СЮДА";

        public static async Task<bool> SendAsync(string text, bool ignoreCooldown = false)
        {
            if (!IsConfigured)
            {
                LastError = "VK не настроен (заполните VkConfig.cs)";
                return false;
            }

            if (!ignoreCooldown && (DateTime.Now - _lastSent).TotalMinutes < CooldownMinutes)
                return false;

            try
            {
                // VK API требует POST с параметрами в теле запроса (form-urlencoded)
                var parameters = new Dictionary<string, string>
                {
                    ["user_id"]      = VkConfig.UserId,
                    ["message"]      = text,
                    ["random_id"]    = new Random().Next(1, int.MaxValue).ToString(),
                    ["access_token"] = VkConfig.AccessToken,
                    ["v"]            = VkConfig.ApiVersion,
                };

                var content = new FormUrlEncodedContent(parameters);
                var resp = await _http.PostAsync(
                    "https://api.vk.com/method/messages.send", content);

                string body = await resp.Content.ReadAsStringAsync();

                // Успешный ответ: {"response": 12345}
                // Ошибка:         {"error": {"error_code": X, "error_msg": "..."}}
                if (body.Contains("\"response\"") && !body.Contains("\"error\""))
                {
                    _lastSent = DateTime.Now;
                    LastError = "";
                    return true;
                }

                // Извлекаем текст ошибки для журнала
                LastError = ParseVkError(body);
                return false;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }

        // Простой парсер ошибки из JSON без лишних зависимостей
        private static string ParseVkError(string json)
        {
            // Ищем "error_msg":"текст ошибки"
            const string key = "\"error_msg\":\"";
            int start = json.IndexOf(key, StringComparison.Ordinal);
            if (start < 0) return $"Неизвестная ошибка VK: {json}";
            start += key.Length;
            int end = json.IndexOf('"', start);
            if (end < 0) return json;
            return "VK ошибка: " + json[start..end];
        }
    }
}
