using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ArkSetup
{
    internal static class I18n
    {
        public static readonly string[] Codes = { "en", "ru", "ja", "zh-Hans", "ko", "es", "pt-BR" };
        public static readonly string[] Names = { "English", "Русский", "日本語", "简体中文", "한국어", "Español", "Português (Brasil)" };
        private static string code = Normalize(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) ?? "en";
        public static string Code
        {
            get { return code; }
            set
            {
                string selected = Normalize(value);
                if (selected == null) throw new ArgumentException("--lang en | ru | ja | zh-Hans | ko | es | pt-BR");
                code = selected;
            }
        }

        private static string Normalize(string language)
        {
            switch ((language ?? "").ToLowerInvariant())
            {
                case "en": case "en-us": case "en-gb": return "en";
                case "ru": case "ru-ru": return "ru";
                case "ja": case "ja-jp": return "ja";
                case "zh": case "zh-hans": case "zh-cn": case "zh-sg": return "zh-Hans";
                case "ko": case "ko-kr": return "ko";
                case "es": case "es-es": case "es-mx": case "es-419": return "es";
                case "pt": case "pt-br": return "pt-BR";
                default: return null;
            }
        }

        // Only embedded, reviewed catalogs are read. Keep inserted file names and paths opaque.
        private static readonly Lazy<Dictionary<string, Dictionary<string, string>>> Catalogs =
            new Lazy<Dictionary<string, Dictionary<string, string>>>(LoadCatalogs);

        private static List<string> ReadRows(string language)
        {
            var rows = new List<string>();
            string name = "locales." + language + ".tsv";
            using (var stream = typeof(I18n).Assembly.GetManifestResourceStream(name))
            using (var reader = new StreamReader(stream, new UTF8Encoding(false, true)))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    string id = (rows.Count + 1).ToString("D3", CultureInfo.InvariantCulture) + "\t";
                    if (!line.StartsWith(id, StringComparison.Ordinal) || line.Length == id.Length)
                        throw new InvalidDataException(name);
                    rows.Add(line.Substring(id.Length));
                }
            }
            return rows;
        }

        private static Dictionary<string, Dictionary<string, string>> LoadCatalogs()
        {
            var catalogs = new Dictionary<string, Dictionary<string, string>>();
            var keys = ReadRows("en");
            foreach (string language in Codes)
            {
                if (language == "en" || language == "ru") continue;
                var rows = ReadRows(language);
                if (keys.Count != rows.Count) throw new InvalidDataException(language);
                var entries = new Dictionary<string, string>(StringComparer.Ordinal);
                for (int i = 0; i < keys.Count; ++i) entries.Add(keys[i], rows[i]);
                catalogs.Add(language, entries);
            }
            return catalogs;
        }

        private static string Localize(string english)
        {
            if (Code == "en") return english;
            string key = english.Trim();
            string translated;
            if (!Catalogs.Value[Code].TryGetValue(key, out translated)) return english;
            int start = english.Length - english.TrimStart().Length;
            return english.Substring(0, start) + translated + english.Substring(start + key.Length);
        }

        public static string T(string ru, string en)
        {
            return Code == "ru" ? ru : Localize(en);
        }

        private static readonly Dictionary<string, string> Messages = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "XInput отсутствует или DLL неизвестна. Импорт и перезапись заблокированы.", "XInput is missing or unknown. Import and replacement are blocked." },
            { "Проверить [Settings] не удалось. Нужен один раздел и SeparateTransferProfiles=1.", "Check the preset. It needs one [Settings] section and SeparateTransferProfiles=1." },
            { "Повреждена резервная копия ручной установки.", "Manual installation backup did not pass validation." },
            { "Доступен импорт с резервной копией. Сторонняя графика сохранится.", "Import with backup is available. Third-party graphics files will stay in place." },
            { "Доступно обновление 0.1.0 → 0.2.0.", "Update available from 0.1.0 to 0.2.0." },
            { "Клиент не выбран", "No game selected" },
            { "Не определена", "Unknown" },
            { "Не удалось определить видеокарту", "Could not identify the graphics card" },
            { "Папка игры не найдена.", "Game folder not found." },
            { "Укажите ARK, ShooterGame, Win64 или ShooterGame.exe.", "Select the ARK, ShooterGame or Win64 folder, or ShooterGame.exe." },
            { "Не найдены ресурсы игры и ShooterGame.uproject.", "Game assets or ShooterGame.uproject are missing." },
            { "Клиент Epic Games пока не поддерживается.", "The Epic Games version is not supported yet." },
            { "Неизвестный клиент. Поддерживается только Steam Win64 PreAquatica 358.26.", "Unrecognized game version. Only Steam Win64 PreAquatica 358.26 is supported." },
            { "Прервана операция. Не запускайте игру. Проверьте ARK-SplitScreen-Backup и unfinished.txt.", "An operation was interrupted. Do not start the game. Check ARK-SplitScreen-Backup and unfinished.txt." },
            { "Другая или повреждённая установка. Используйте её исходный установщик.", "This installation is incompatible or damaged. Use the original installer." },
            { "Резервная копия Engine.ini не прошла проверку.", "The Engine.ini backup failed verification." },
            { "Выберите каталог игры для проверки.", "Select a game folder to check." },
            { "Неизвестный клиент", "Unrecognized game version" },
            { "Копия · 358.26", "Copy · 358.26" },
            { "Клиент проверен. Мод не установлен.", "Game verified. The mod is not installed." },
            { "Установлен SplitScreen.", "SplitScreen is installed." },
            { "Установлен SplitScreen + HSF.", "SplitScreen + HSF is installed." },
            { "Обнаружены сторонние дополнения. Для HSF нужна чистая конфигурация ReShade.", "Third-party add-ons detected. HSF requires a clean ReShade configuration." },
            { "Проверьте SeparateTransferProfiles в ArkSplitscreen.ini. Переносы при отключённой изоляции опасны.", "Check SeparateTransferProfiles in ArkSplitscreen.ini. Transfers are unsafe when profile isolation is off." },
            { "HSF пока без замеров. Откройте мир в окне без рамки, оставьте игру активной на минуту и проверьте снова.", "No HSF samples yet. Open a world in borderless windowed mode, keep the game in focus for a minute and check again." },
            { "Журнал HSF недоступен. Генерация кадров не проверена.", "HSF log unavailable. Could not verify frame generation." },
            { "Нет доступа к HSF.log. Генерация кадров не проверена.", "Access to HSF.log denied. Could not verify frame generation." },
            { "Уже выполняется другая установка.", "Another installation is already running." },
            { "Неизвестная операция.", "Unknown operation." },
            { "Проверка SHA-256 и состояния клиента", "Checking SHA-256 hashes and game status" },
            { "Этот мастер здесь ещё ничего не устанавливал.", "Setup has not installed anything here yet." },
            { "Не найдена поддерживаемая NVIDIA RTX. Доступен профиль SplitScreen.", "No supported NVIDIA RTX GPU detected. SplitScreen alone is available." },
            { "Файлы игры изменились. Повторите установку.", "Game files changed. Run setup again." },
            { "В Engine.ini выключено разделение экрана. Повторите установку.", "Split-screen is disabled in Engine.ini. Run setup again." },
            { "Проверено", "Verified" },
            { "Проверка совместимости компонентов", "Checking component compatibility" },
            { "Повторная сверка файлов", "Rechecking files" },
            { "Конфигурация изменилась во время установки.", "The configuration changed during installation." },
            { "Готово", "Done" },
            { "Файлы и настройки уже в порядке.", "Files and settings are already up to date." },
            { "Выберите папку ARK.", "Select your ARK folder." },
            { "Выберите абсолютный путь на локальном диске.", "Choose an absolute path on a local drive." },
            { "Установка поддерживается только на локальном диске.", "You can install only on a local drive." },
            { "Нужна папка ARK, а не корень диска.", "Select the ARK folder instead of the drive root." },
            { "Слишком длинный путь. Выберите более короткий путь к игре.", "Path too long. Choose a shorter path to the game." },
            { "Некорректный путь в пакете.", "Invalid package path." },
            { "Недопустимый путь за пределами каталога.", "The path points outside the target folder." },
            { "Недостаточно места для безопасной установки.", "Insufficient disk space for a safe installation." },
            { "Папка транзакции уже существует.", "The transaction folder already exists." },
            { "Подготовка файлов и резервной копии", "Preparing files and backup" },
            { "Недопустимая длина пути в графическом пакете.", "Invalid path length in the graphics package." },
            { "Недопустимый путь в графическом пакете.", "Invalid path in the graphics package." },
            { "Повреждён список контрольных сумм HSF.", "The HSF checksum list is damaged." },
            { "Неполный список файлов HSF.", "The HSF file list is incomplete." },
            { "Загрузка прервана до конца файла.", "The download ended before the entire file was received." },
            { "Размер файла превышает ожидаемый.", "The file is larger than expected." },
            { "Переход на неизвестный адрес запрещён.", "Blocked a redirect to an unapproved address." },
            { "Некорректное перенаправление при загрузке.", "Invalid download redirect." },
            { "Неизвестная версия iMMERSE.", "Unknown iMMERSE version." },
            { "Повреждённая папка в архиве.", "Invalid directory entry in the archive." },
            { "Сверка файлов HSF, ReShade и LaunchPad", "Verifying HSF, ReShade and LaunchPad files" },
            { "Все файлы графического профиля проверены", "All graphics profile files verified" },
            { "Укажите --game и полный путь.", "Specify --game followed by the full path." },
            { "Прочитайте условия HSF и укажите --accept-hsf.", "Read the HSF terms and specify --accept-hsf." },
            { "Мод удалён.", "Mod removed." },
            { "SplitScreen + HSF установлен.", "SplitScreen + HSF installed." },
            { "SplitScreen установлен.", "SplitScreen installed." },
            { "Изменения отменены.", "Changes rolled back." }
        };

        // Everything after a prefix is a literal value, often a file name or path.
        private static readonly Dictionary<string, string> Prefixes = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Нет ресурса комплекта: ", "Missing setup resource: " },
            { "Ошибка проверки пакета: ", "Package verification failed for " },
            { "В пути установки обнаружена ссылка: ", "Link detected in the installation path: " },
            { "Вместо файла найдена папка: ", "Expected a file but found a folder: " },
            { "Неожиданный размер файла ", "Unexpected file size for " },
            { "Конфликт имён: ", "Name conflict: " },
            { "Повтор операции: ", "Duplicate operation for " },
            { "Файл изменился во время проверки: ", "File changed during verification: " },
            { "Ошибка записи: ", "Failed to write " },
            { "Применение изменений · ", "Applying changes · " },
            { "Файл не прошёл итоговую проверку: ", "Final verification failed for " },
            { "Ошибка ответа или неверный размер ", "Invalid response or incorrect file size for " },
            { "Истекло время загрузки ", "Download timed out for " },
            { "Слишком много перенаправлений при загрузке ", "Too many redirects while downloading " },
            { "Загрузка ", "Downloading " },
            { "Проверка ", "Verifying " },
            { "В выбранной папке нужен обычный файл ", "The selected folder must contain a regular file named " },
            { "Неверный размер ", "Incorrect file size for " },
            { "Не совпала контрольная сумма SHA-256 для ", "SHA-256 mismatch for " },
            { "Слишком много файлов в архиве ", "Too many files in " },
            { "Повтор или недопустимое имя в ", "Duplicate or invalid entry name in " },
            { "Неожиданный файл или размер в ", "Unexpected file or file size in " },
            { "Не удалось проверить файл ", "Could not verify " },
            { "Для параметра требуется значение: ", "A value is required for " },
        };

        // Only match complete messages. Captured values are never translated.
        private static readonly string[,] Patterns =
        {
            { @"^Закройте ARK и HSF перед установкой \((.+)\)\.\z", "Close ARK and HSF before installing ($1)." },
            { @"^Проверьте конфликт с графическим модом: (.+)\. Установка HSF остановлена\.\z", "Check for a graphics mod conflict with $1. HSF installation stopped." },
            { @"^Чужой файл (.+)\. Ничего не перезаписано\. Выберите чистую копию или уберите конфликт вручную\.\z", "Unmanaged file found ($1). No files were overwritten. Choose a clean copy or resolve the conflict manually." },
            { @"^Изменённый файл (.+)\. Для сохранности операция остановлена\.\z", "File modified ($1). Setup stopped to protect your changes." },
            { @"^Нет файла (.+)\. Повторите установку этого профиля\.\z", "Missing file ($1). Reinstall this profile." },
            { @"^Не удалось скачать (\S+) с (\S+)\. Проверьте подключение или выберите локальные файлы\.\z", "Could not download $1 from $2. Check your connection or select local files." },
            { @"^Проверены файлы профиля \((\d+)\) и bUseSplitscreen\.\z", "Verified $1 profile files and bUseSplitscreen." },
            { @"^В конце HSF\.log генерация не подтверждена\. Последний замер в ([\d:]+)\. Убедитесь, что окно ARK активно, и проверьте вкладку HSF в ReShade\.\z", "Recent HSF.log entries do not confirm frame generation. Last sample at $1. Keep ARK in focus and check the HSF tab in ReShade." },
            { @"^HSF\.log · ([\d:]+) · генерация ×([\d.]+) · ([\d.]+) → ([\d.]+) кадр/с\.\z", "HSF.log · $1 · frame generation ×$2 · $3 → $4 FPS." },
            { @"^HSF\.log · ([\d:]+) · генерация ×([\d.]+) · ([\d.]+) → ([\d.]+) кадр/с\. В последнем замере генерация уже не работала\.\z", "HSF.log · $1 · frame generation ×$2 · $3 → $4 FPS. Frame generation was off in the latest sample." }
        };

        public static string Message(string value)
        {
            if (Code == "ru" || String.IsNullOrEmpty(value)) return value;

            string translation;
            if (Messages.TryGetValue(value, out translation)) return Localize(translation);
            foreach (var prefix in Prefixes)
                if (value.StartsWith(prefix.Key, StringComparison.Ordinal))
                    return Localize(prefix.Value) + value.Substring(prefix.Key.Length);

            // The verification report and rollback errors contain a second message.
            if (value.StartsWith("Проверены файлы профиля (", StringComparison.Ordinal))
            {
                int split = value.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                if (split > 0) return Message(value.Substring(0, split)) + "\r\n\r\n" + Message(value.Substring(split + 4));
            }
            const string rolledBack = "Изменения отменены. ";
            if (value.StartsWith(rolledBack, StringComparison.Ordinal))
                return Localize("Changes rolled back. ") + Message(value.Substring(rolledBack.Length));

            const string incomplete = "Неполный откат, не запускайте игру. Резервная копия: ";
            if (value.StartsWith(incomplete, StringComparison.Ordinal))
            {
                // A backup path may include spaces. The transaction ID ends the path.
                string rest = value.Substring(incomplete.Length);
                var id = Regex.Match(rest, @"\\\d{8}-\d{6}-[0-9a-f]{8} ");
                int end = id.Success ? id.Index + id.Length : rest.Length;
                return Localize("Rollback incomplete. Do not start the game. Backup: ") + rest.Substring(0, end) + Message(rest.Substring(end));
            }

            // The operation summary may already be localized by T().
            const string backup = " Копия изменений в ";
            int path = value.IndexOf(backup + @"ShooterGame\", StringComparison.Ordinal);
            if (path > 0)
                return Message(value.Substring(0, path)) + Localize(" Backup saved in ") + value.Substring(path + backup.Length);

            for (int i = 0; i < Patterns.GetLength(0); i++)
            {
                var match = Regex.Match(value, Patterns[i, 0]);
                if (match.Success) return match.Result(Localize(Patterns[i, 1]));
            }
            return value;
        }
    }
}
