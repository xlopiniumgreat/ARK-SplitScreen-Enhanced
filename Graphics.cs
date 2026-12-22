// Graphics packages for the optional, single-player installation profile.
// The installer contains only the manifest and the ReShade license. All downloads
// are verified before ZIP parsing and no vendor setup executable is launched.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace ArkSetup
{
    internal static class GraphicsPack
    {
        private const string Revision = "f57d3afa1ebe5d1fd6152d4f6fb9a2e75bd1d1cb";
        private const string ImRoot = "iMMERSE-" + Revision + "/";
        private const int FileCount = 53;
        private const int MaxFile = 24 * 1024 * 1024;
        private const int MaxTotal = 64 * 1024 * 1024;

        private class Package
        {
            internal readonly string Name, Sha256;
            internal readonly Uri Source;
            internal readonly int Size, Offset, Start, End;
            internal Package(string name, string url, int size, string sha256, int offset, int start, int end)
            {
                Name = name;
                Source = new Uri(url);
                Size = size;
                Sha256 = sha256;
                Offset = offset;
                Start = start;
                End = end;
            }
        }

        private static readonly Package Hsf = new Package("HSF-0.13.zip",
            "https://github.com/Capt-Hunter/HSF/releases/download/v0.13/HSF-0.13.zip", 20959771,
            "16A26A0D9ECA20694B22618125EF9F7F97A1F3FC1AE9331C5C733D3834349243", 0, 12, 39);
        // The pinned hash identifies this exact self-extracting archive layout.
        // Offset points to the ZIP data following the unused Windows PE stub.
        private static readonly Package ReShade = new Package("ReShade_Setup_6.8.0_Addon.exe",
            "https://reshade.me/downloads/ReShade_Setup_6.8.0_Addon.exe", 4318424,
            "AFE4C8F13048306307983B8B3D41D5BF00A86820440B0E57DEA10950E1176445", 153088, 40, 48);
        private static readonly Package LaunchPad = new Package("iMMERSE.zip",
            "https://codeload.github.com/martymcmodding/iMMERSE/zip/" + Revision, 1075075,
            "F9B0C851C4F184743561AA90D1CE503260CF1E7B5C0E8C34AD5CDCEE3C151A6A", 0, 49, 53);

        // Only simple relative names from pinned upstream packages are allowed.
        private static void CheckName(string relative)
        {
            if (relative.Length == 0 || relative.Length > 160)
                throw new InvalidDataException("Недопустимая длина пути в графическом пакете.");
            foreach (string part in relative.Split('\\'))
            {
                if (!Regex.IsMatch(part, @"\A[A-Za-z0-9_-][A-Za-z0-9_.-]*\z") ||
                    part.EndsWith(".", StringComparison.Ordinal) ||
                    Regex.IsMatch(part, @"\A(?:CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(?:\.|\z)",
                        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                    throw new InvalidDataException("Недопустимый путь в графическом пакете.");
            }
        }

        public static Dictionary<string, string> Hashes()
        {
            var results = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using (var input = new StringReader(new UTF8Encoding(false, true).GetString(Engine.Resource("graphics.tsv"))))
            {
                string line;
                while ((line = input.ReadLine()) != null)
                {
                    string[] parts = line.Split('\t');
                    if (parts.Length != 2 || !Regex.IsMatch(parts[0], @"\A[0-9A-F]{64}\z") || results.ContainsKey(parts[1]))
                        throw new InvalidDataException("Повреждён список контрольных сумм HSF.");
                    CheckName(parts[1]);
                    results.Add(parts[1], parts[0]);
                }
            }
            if (results.Count != FileCount) throw new InvalidDataException("Неполный список файлов HSF.");
            return results;
        }

        private static byte[] ReadExact(Stream stream, int size, Action<int> onRead)
        {
            var bytes = new byte[size];
            int pos = 0;
            while (pos < size)
            {
                int count = stream.Read(bytes, pos, Math.Min(size - pos, 65536));
                if (count == 0) throw new InvalidDataException("Загрузка прервана до конца файла.");
                pos += count;
                if (onRead != null) onRead(pos);
            }
            if (stream.ReadByte() != -1) throw new InvalidDataException("Размер файла превышает ожидаемый.");
            return bytes;
        }

        private static bool Allowed(Package item, Uri url)
        {
            return url.IsAbsoluteUri && url.Scheme == Uri.UriSchemeHttps && url.Port == 443 &&
                url.UserInfo.Length == 0 && url.Fragment.Length == 0 &&
                (url.IdnHost == item.Source.IdnHost ||
                 (item == Hsf && url.IdnHost == "release-assets.githubusercontent.com"));
        }

        private static byte[] Download(Package item, Action<int> report)
        {
            // Legacy csc-built applications may default to SSL 3 and TLS 1.0.
            // Require TLS 1.2 for this installer. Do not change certificate checks.
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            Uri url = item.Source;
            var elapsed = Stopwatch.StartNew();
            for (int hop = 0; hop <= 3; hop++)
            {
                if (!Allowed(item, url)) throw new InvalidDataException("Переход на неизвестный адрес запрещён.");
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.AllowAutoRedirect = false;
                req.UserAgent = "ArkSplitScreenEnhanced/0.2.0";
                req.Timeout = 30000;
                req.ReadWriteTimeout = 30000;
                HttpWebResponse response;
                try { response = (HttpWebResponse)req.GetResponse(); }
                catch (WebException e)
                {
                    if (e.Response != null) e.Response.Close();
                    throw new IOException("Не удалось скачать " + item.Name + " с " + item.Source.Host +
                        ". Проверьте подключение или выберите локальные файлы.", e);
                }
                using (response)
                {
                    int status = (int)response.StatusCode;
                    if (status == 301 || status == 302 || status == 303 || status == 307 || status == 308)
                    {
                        Uri next;
                        if (!Uri.TryCreate(url, response.Headers["Location"], out next))
                            throw new InvalidDataException("Некорректное перенаправление при загрузке.");
                        url = next;
                        continue;
                    }
                    if (status != 200 || (response.ContentLength != -1 && response.ContentLength != item.Size))
                        throw new InvalidDataException("Ошибка ответа или неверный размер " + item.Name);
                    using (var input = response.GetResponseStream())
                        return ReadExact(input, item.Size, delegate(int count) {
                            if (elapsed.Elapsed.TotalSeconds > 180)
                                throw new IOException("Истекло время загрузки " + item.Name);
                            report(count);
                        });
                }
            }
            throw new InvalidDataException("Слишком много перенаправлений при загрузке " + item.Name);
        }

        private static byte[] Load(Package item, string folder, Action<int, string> progress)
        {
            bool online = String.IsNullOrEmpty(folder);
            string label = (online ? "Загрузка " : "Проверка ") + item.Name;
            int last = item.Start;
            progress(last, label);
            Action<int> report = delegate(int count) {
                int now = item.Start + (item.End - item.Start) * count / item.Size;
                if (now > last) { last = now; progress(now, label); }
            };
            byte[] data;
            if (online)
            {
                data = Download(item, report);
            }
            else
            {
                string path = Path.Combine(folder, item.Name);
                if (!File.Exists(path) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("В выбранной папке нужен обычный файл " + item.Name);
                using (var input = File.OpenRead(path))
                {
                    if (input.Length != item.Size)
                        throw new InvalidDataException("Неверный размер " + item.Name);
                    data = ReadExact(input, item.Size, report);
                }
            }
            if (Engine.Hash(data) != item.Sha256)
                throw new InvalidDataException("Не совпала контрольная сумма SHA-256 для " + item.Name);
            return data;
        }

        private static string Select(Package item, string name)
        {
            if (item == Hsf) return name == "hsf.addon32" ? null : name;
            if (item == ReShade) return name == "ReShade64.dll" ? "dxgi.dll" : null;
            if (!name.StartsWith(ImRoot, StringComparison.Ordinal))
                throw new InvalidDataException("Неизвестная версия iMMERSE.");
            name = name.Substring(ImRoot.Length);
            if (name == "LICENSE") return "licenses/iMMERSE-LICENSE.txt";
            if (name == "Shaders/MartysMods_LAUNCHPAD.fx" ||
                (name.StartsWith("Shaders/MartysMods/", StringComparison.Ordinal) &&
                 name.EndsWith(".fxh", StringComparison.Ordinal)) ||
                name == "Textures/iMMERSE_bluenoise_opt.png" || name == "Textures/iMMERSE_bluenoise_temporal.png")
                return "reshade-shaders/" + name;
            return null;
        }

        private static void Unpack(Package item, byte[] raw, Dictionary<string, string> allowed,
                                   Dictionary<string, byte[]> result, ref int remaining)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var buffer = new MemoryStream(raw, item.Offset, raw.Length - item.Offset, false))
            using (var archive = new ZipArchive(buffer, ZipArchiveMode.Read))
            {
                if (archive.Entries.Count > 64)
                    throw new InvalidDataException("Слишком много файлов в архиве " + item.Name);
                foreach (var entry in archive.Entries)
                {
                    string path = entry.FullName;
                    bool dir = path.EndsWith("/", StringComparison.Ordinal);
                    string relative = dir ? path.Substring(0, path.Length - 1) : path;
                    if (relative.IndexOf('\\') != -1 || !seen.Add(relative))
                        throw new InvalidDataException("Повтор или недопустимое имя в " + item.Name);
                    CheckName(relative.Replace('/', '\\'));
                    if (dir)
                    {
                        if (entry.Length != 0) throw new InvalidDataException("Повреждённая папка в архиве.");
                        continue;
                    }
                    string selected = Select(item, path);
                    if (selected == null) continue;
                    string target = selected.Replace('/', '\\');
                    if (!allowed.ContainsKey(target) || result.ContainsKey(target) ||
                        entry.Length <= 0 || entry.Length > MaxFile || entry.Length > remaining)
                        throw new InvalidDataException("Неожиданный файл или размер в " + item.Name);
                    remaining -= (int)entry.Length;
                    using (var stream = entry.Open())
                        result.Add(target, ReadExact(stream, (int)entry.Length, null));
                }
            }
        }

        public static Dictionary<string, byte[]> Get(string folder, Action<int, string> progress)
        {
            if (progress == null) progress = delegate {};
            var allowed = Hashes();
            var result = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            result.Add(@"licenses\ReShade-LICENSE.md", Engine.Resource("ReShade-LICENSE.md"));
            int remaining = MaxTotal - result[@"licenses\ReShade-LICENSE.md"].Length;
            foreach (var item in new Package[] { Hsf, ReShade, LaunchPad })
            {
                byte[] raw = Load(item, folder, progress);
                Unpack(item, raw, allowed, result, ref remaining);
            }
            progress(54, "Сверка файлов HSF, ReShade и LaunchPad");
            foreach (var pair in allowed)
            {
                byte[] data;
                if (!result.TryGetValue(pair.Key, out data) || Engine.Hash(data) != pair.Value)
                    throw new InvalidDataException("Не удалось проверить файл " + pair.Key);
            }
            progress(55, "Все файлы графического профиля проверены");
            return result;
        }
    }
}
