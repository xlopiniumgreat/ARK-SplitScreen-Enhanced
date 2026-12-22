using System;
using System.Linq;
using System.Text;
using ArkSetup;

internal static class EngineIniTests
{
    const string H = "[/Script/EngineSettings.GameMapsSettings]";
    const string Key = "bUseSplitscreen=";
    static int checks;
    static void Check(bool success)
    {
        ++checks;
        if (!success) throw new Exception("EngineIni test " + checks + " failed");
    }

    static byte[] Encode(Encoding encoding, string text)
    {
        return encoding.GetPreamble().Concat(encoding.GetBytes(text)).ToArray();
    }

    static void RoundTrip(Encoding encoding, string before, string enabled)
    {
        byte[] source = Encode(encoding, before);
        byte[] after = EngineIni.Enable(source);
        Check(after.SequenceEqual(Encode(encoding, enabled)));
        Check(EngineIni.Enabled(after));
        Check(EngineIni.Enable(after).SequenceEqual(after));
        Check(EngineIni.Restore(after, source).SequenceEqual(Encode(encoding, before)));
    }

    public static void Main()
    {
        Check(!EngineIni.Enabled(null));
        Check(EngineIni.Restore(null, null) == null);
        Check(EngineIni.Restore(EngineIni.Enable(null), null) == null);
        Check(!EngineIni.Enabled(Encoding.UTF8.GetBytes("[other]\n" + Key + "True\n" + H + "\n;" + Key + "True")));
        foreach (Encoding enc in new Encoding[] { new UTF8Encoding(false), Encoding.UTF8, Encoding.Unicode,
            Encoding.BigEndianUnicode, new UnicodeEncoding(false,false), new UnicodeEncoding(true,false) })
        {
            // A file with neither content nor BOM defaults to UTF-8.
            if (enc.GetPreamble().Length != 0 || enc.CodePage == 65001)
                RoundTrip(enc, "", H + "\r\n" + Key + "True\r\n");
            RoundTrip(enc, "[Other]\n" + Key + "False\n", "[Other]\n" + Key + "False\n" + H + "\n" + Key + "True\n");
            RoundTrip(enc, H, H + "\r\n" + Key + "True");
            RoundTrip(enc, H + "\r\n[Other]\n", H + "\r\n" + Key + "True\r\n[Other]\n");
            string start = H + " ; test\nX=1\r\n; old key\n\tBUSESPLITSCREEN  =  ";
            string end = "\t; first\n[Other]\r" + Key + "False\n" + H.ToLowerInvariant() + "\n" + Key;
            string src = start + "False" + end + "0; second";
            string installed = start + "True" + end + "True; second";
            RoundTrip(enc, src, installed);
            RoundTrip(enc, H + "\n" + Key + "1\n" + Key + "TrUE", H + "\n" + Key + "1\n" + Key + "TrUE");
            string patch = "\n; added\n[Other]\n" + Key + "False\nZ=Игрок";
            Check(EngineIni.Restore(Encode(enc,installed + patch), Encode(enc,src)).SequenceEqual(Encode(enc,src + patch)));
            Check(EngineIni.Restore(Encode(enc,H + "\n" + Key + "True" + patch), Encode(enc,src))
                .SequenceEqual(Encode(enc,H + "\n" + Key + "0" + patch)));
            Check(EngineIni.Restore(Encode(enc,H + "\n" + Key + "True\nNew=2\n"), null)
                .SequenceEqual(Encode(enc,H + "\nNew=2\n")));
            Check(EngineIni.Restore(Encode(enc,H + "\n" + Key + "True ; note\n"), Encode(enc,H + "\n"))
                .SequenceEqual(Encode(enc,H + "\n ; note\n")));
        }
        RoundTrip(Encoding.GetEncoding(1251), H + "\n; Пример\n" + Key + "0", H + "\n; Пример\n" + Key + "True");
        Console.WriteLine("PASS {0} Engine.ini checks", checks);
    }
}
