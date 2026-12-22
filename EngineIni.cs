using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace ArkSetup
{
    internal static class EngineIni
    {
        const string Section = "/Script/EngineSettings.GameMapsSettings";
        const string Header = "[" + Section + "]";
        static readonly Regex Heading = new Regex(@"^[ \t]*\[([^\]]*)\]");
        static readonly Regex Setting = new Regex(
            @"^([ \t]*bUseSplitscreen[ \t]*=[ \t]*)([^;#]*?)([ \t]*(?:[;#].*)?)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        sealed class Document
        {
            readonly Encoding encoding;
            readonly string[] parts;
            readonly List<int> keys = new List<int>();
            readonly List<string> values = new List<string>();
            int header = -1, next = -1;

            public Document(byte[] data)
            {
                data = data ?? new byte[0];
                // Keep the original BOM and each line ending. Single-byte fallback is
                // lossless for older ANSI files because the managed setting is ASCII.
                if (data.Length >= 2 && data[0] == 255 && data[1] == 254)
                    encoding = new UnicodeEncoding(false, true, true);
                else if (data.Length >= 2 && data[0] == 254 && data[1] == 255)
                    encoding = new UnicodeEncoding(true, true, true);
                else if (data.Length >= 4 && data[1] == 0 && data[3] == 0)
                    encoding = new UnicodeEncoding(false, false, true);
                else if (data.Length >= 4 && data[0] == 0 && data[2] == 0)
                    encoding = new UnicodeEncoding(true, false, true);
                else
                    encoding = new UTF8Encoding(data.Length >= 3 && data[0] == 239 &&
                                                data[1] == 187 && data[2] == 191, true);
                int skip = encoding.GetPreamble().Length;
                string text;
                try { text = encoding.GetString(data, skip, data.Length - skip); }
                catch (DecoderFallbackException)
                {
                    if (skip != 0 || encoding.CodePage != 65001) throw;
                    encoding = Encoding.GetEncoding(28591);
                    text = encoding.GetString(data);
                }
                parts = Regex.Split(text, @"(\r\n|\n|\r)");
                bool active = false;
                for (int i = 0; i < parts.Length; i += 2)
                {
                    Match section = Heading.Match(parts[i]);
                    if (section.Success)
                    {
                        if (active) next = i;
                        active = String.Equals(section.Groups[1].Value.Trim(), Section, StringComparison.OrdinalIgnoreCase);
                        if (active) { header = i; next = -1; }
                    }
                    else if (active)
                    {
                        Match key = Setting.Match(parts[i]);
                        if (key.Success) { keys.Add(i); values.Add(key.Groups[2].Value); }
                    }
                }
            }

            static bool IsOn(string value)
            {
                return value == "1" || String.Equals(value, "True", StringComparison.OrdinalIgnoreCase);
            }

            public bool Enabled { get { return values.Count > 0 && values.TrueForAll(IsOn); } }

            public byte[] Edit(Document original)
            {
                bool remove = original != null && original.keys.Count == 0;
                string newline = parts.Length > 1 ? parts[1] : "\r\n";
                if (keys.Count == 0 && !remove)
                {
                    string value = original == null ? "True" : original.values[original.values.Count - 1];
                    string line = "bUseSplitscreen=" + value;
                    if (next >= 0)
                        parts[next] = line + parts[next - 1] + parts[next];
                    else
                    {
                        int end = parts.Length - 1;
                        bool missingNewline = parts[end].Length != 0;
                        if (missingNewline) parts[end] += newline;
                        if (header < 0) parts[end] += Header + newline;
                        parts[end] += line + (missingNewline ? "" : newline);
                    }
                }
                for (int n = 0; n < keys.Count; ++n)
                {
                    int i = keys[n];
                    Match key = Setting.Match(parts[i]);
                    if (remove)
                    {
                        parts[i] = key.Groups[3].Value;
                        if (String.IsNullOrWhiteSpace(parts[i]))
                        {
                            parts[i] = "";
                            if (i + 1 < parts.Length) parts[i + 1] = "";
                        }
                    }
                    else
                    {
                        // If UE collapsed duplicates, restore the last effective value.
                        if (original == null && IsOn(values[n])) continue;
                        string value = original == null ? "True" :
                            original.values[Math.Max(0, original.values.Count - keys.Count + n)];
                        parts[i] = key.Groups[1].Value + value + key.Groups[3].Value;
                    }
                }
                if (remove && original.header < 0 && header >= 0 && parts[header] == Header)
                {
                    bool empty = true;
                    for (int i = header + 2; i < (next < 0 ? parts.Length : next); i += 2)
                        if (parts[i].Length != 0) empty = false;
                    if (empty)
                    {
                        parts[header] = "";
                        if (header + 1 < parts.Length) parts[header + 1] = "";
                    }
                }
                byte[] prefix = encoding.GetPreamble(), body = encoding.GetBytes(String.Concat(parts));
                if (prefix.Length == 0) return body;
                byte[] result = new byte[prefix.Length + body.Length];
                prefix.CopyTo(result, 0);
                body.CopyTo(result, prefix.Length);
                return result;
            }
        }

        public static bool Enabled(byte[] current) { return new Document(current).Enabled; }
        public static byte[] Enable(byte[] current) { return new Document(current).Edit(null); }
        public static byte[] Restore(byte[] current, byte[] baseline)
        {
            if (current == null) return null;
            Document original = new Document(baseline);
            byte[] installed = original.Edit(null);
            if (current.Length == installed.Length)
            {
                int i = 0;
                while (i < current.Length && current[i] == installed[i]) ++i;
                if (i == current.Length) return baseline;
            }
            return new Document(current).Edit(original);
        }
    }
}
