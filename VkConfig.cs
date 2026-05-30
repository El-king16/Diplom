namespace BoilerAutomation
{
    /// <summary>
    /// ══════════════════════════════════════════════════
    ///  ВСТАВЬТЕ СЮДА СВОИ ДАННЫЕ ВКонтакте
    /// ══════════════════════════════════════════════════
    ///
    /// КАК ПОЛУЧИТЬ ACCESS TOKEN СООБЩЕСТВА:
    ///   1. Откройте ваше сообщество → Управление
    ///   2. Настройки → Работа с API → Ключи доступа
    ///   3. Нажмите «Создать ключ»
    ///   4. Отметьте разрешение «Сообщения сообщества» ✓
    ///   5. Скопируйте полученный токен
    ///
    /// КАК УЗНАТЬ СВОЙ USER ID:
    ///   1. Откройте vk.com и войдите в аккаунт
    ///   2. Перейдите на свою страницу
    ///   3. Цифры в URL (vk.com/id123456789) — это ваш ID
    ///      Или используйте сайт: vk.com/idXXX → смотрите URL
    ///
    /// ВАЖНО: Перед первой отправкой напишите сообщество
    ///        любое сообщение — иначе VK заблокирует отправку.
    ///
    /// ══════════════════════════════════════════════════
    /// </summary>
    public static class VkConfig
    {
        // ↓↓↓ ТОКЕН СООБЩЕСТВА ВКонтакте ↓↓↓
        public const string AccessToken = "vk1.a.NhSNqQskVWPrdP1gTY7-8f8cy5ZHaDIXFQXyllBPwNcuE9sRZOWT89-0PDReDglpkSpbJheZIx-X8_gzbNR2rUBrnY8ByBW_2AIt-qw9GzTbnp63F_C0I-sk3payJQOAF-1o9o12tb6VEINYg8WJPg37tJggUa11HZzjwH4gJgdr1C4EvOvAJ25lk2-AfsWNLNJHcuG-c7ZpLgomy0TH3w";

        // ↓↓↓ ВАШ USER ID (числовой, например 123456789) ↓↓↓
        public const string UserId = "230867321";

        // Версия VK API (не менять)
        public const string ApiVersion = "5.131";

        // Пороги давления (бар)
        public const double PressureMin = 1.5;
        public const double PressureMax = 3.5;

        // Путь к файлу данных (относительный или абсолютный)
        public const string DataFilePath = "sensor_data.txt";

        // Интервал обновления (миллисекунды)
        public const int RefreshMs = 5000;
    }
}
