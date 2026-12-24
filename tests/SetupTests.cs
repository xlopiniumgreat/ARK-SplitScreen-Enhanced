using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Globalization;
using System.Threading;

namespace ArkSetup
{
    internal static class SetupTests
    {
        static int passed;
        static void Check(bool success,string detail)
        {
            if(!success)throw new InvalidOperationException(detail);
            passed++;
        }
        static void Reject(string text)
        {
            try { Engine.ImportedPreset(Encoding.UTF8.GetBytes(text)); }
            catch(InvalidDataException) { passed++;return; }
            throw new Exception("Unsafe preset accepted.");
        }
        static void Languages()
        {
            string[] aliases={"en-US","ru-RU","ja-JP","zh","ko-KR","es-MX","pt"};
            Check(I18n.Names.Length==I18n.Codes.Length && I18n.Codes.Length==aliases.Length,"Language menu");
            for(int i=0;i<aliases.Length;i++)
            {
                I18n.Code=aliases[i];
                string code=I18n.Codes[i];
                Check(I18n.Code==code,"Alias "+aliases[i]);
                I18n.Code=code.ToUpperInvariant();
                Check(I18n.Code==code,"Language code "+code);
                var heading=I18n.T("Язык","Language");
                Check(heading==new[]{"Language","Язык","言語","语言","언어","Idioma","Idioma"}[i],"Heading "+code);
                Check(I18n.T("  Язык\r\n","  Language\r\n")=="  "+heading+"\r\n","Formatting "+code);
                string file=@"D:\Мир $1\setup.ini";
                string error=I18n.Message("Изменения отменены. Не совпала контрольная сумма SHA-256 для "+file);
                Check(error.EndsWith(file,StringComparison.Ordinal) && error.Contains("SHA-256"),"File "+code);
                string report=I18n.Message("Проверены файлы профиля (58) и bUseSplitscreen.\r\n\r\n"+
                    "HSF.log · 04:11:45 · генерация ×2.00 · 48.1 → 96.3 кадр/с.");
                Check(new[]{"58","bUseSplitscreen","\r\n\r\n","04:11:45","2.00","48.1","96.3"}.All(report.Contains)
                    && !report.Contains("$") && I18n.Message(report)==report,"Verification "+code);
                Check(code=="ru" || (!report.Contains("Проверены") && !report.Contains("генерация") &&
                    !error.Contains("Изменения") && !error.Contains("Не совпала")),"Translation "+code);
                string backup=@"ShooterGame\ARK-SplitScreen-Backup\20000101-123456-abc12345";
                Check(I18n.Message("Мод удалён. Копия изменений в "+backup).EndsWith(backup,StringComparison.Ordinal),"Backup "+code);
                Check(I18n.Message("Нет файла "+file+". Повторите установку этого профиля.").Contains(file),"Template "+code);
            }
            try { I18n.Code="xx"; throw new Exception("Invalid language"); }
            catch(ArgumentException) { Check(I18n.Code=="pt-BR","Language changed after error"); }
        }
        public static void Main()
        {
            Languages();
            I18n.Code="en";
            var clean=Engine.ImportedPreset(null);
            Check(Encoding.UTF8.GetString(clean).Contains("FixFogTexture=1"),"Default fog fix");
            Check(Engine.KnownManual(Engine.Release020)=="0.2.0","Previous public release");
            Check(Engine.KnownManual(Engine.ManualFogFix)=="20261225.1","Manual fog fix");
            var optOut=Encoding.UTF8.GetString(Engine.ImportedPreset(Encoding.UTF8.GetBytes("[Settings]\nFixFogTexture=0\n")));
            Check(optOut.Contains("FixFogTexture=0") && !optOut.Contains("FixFogTexture=1"),"Keep fog opt-out");
            Check(clean.SequenceEqual(Engine.ImportedPreset(clean)),"Idempotent preset");
            foreach(string nl in new[]{"\r\n","\n","\r"})
            foreach(var encoding in new Encoding[]{new UTF8Encoding(true), Encoding.Unicode, Encoding.GetEncoding(1251)})
            {
                string text="[Settings]"+nl+"; Тест"+nl+"SwapGamepads=0"+nl+"[Other]"+nl+"A=1";
                byte[] original=encoding.GetPreamble().Concat(encoding.GetBytes(text)).ToArray();
                var result=Engine.ImportedPreset(original);
                var decoded=encoding.GetString(result);
                Check(decoded.Contains(nl+"FixFogTexture=1"+nl),"Missing fog setting");
                Check(decoded.Contains(nl+"SeparateTransferProfiles=1"+nl),"Missing profile setting");
                Check(decoded.EndsWith(text.Substring(10),StringComparison.Ordinal),"Original values");
                Check(!decoded.Contains("SwapGamepads=1"),"Overwritten preference");
                Check(Engine.ImportedPreset(result).SequenceEqual(result),"Repeated migration");
            }
            Reject("");Reject("[Other]\na=b");Reject("[Settings]\n[SETTINGS]");
            Reject("[Settings]\nSeparateTransferProfiles=0");
            Reject("[Settings]\nSeparateTransferProfiles=1\nSeparateTransferProfiles=0");
            Reject("[Settings]\nX=1\nx=2");Reject("[Settings]\nX=\0");
            Check(Engine.KnownManual(Engine.Previous)=="0.1.0","Upgrade source");
            Check(Engine.KnownManual(new string('F',64))==null,"Foreign binary");
            Check(Engine.KnownManual(Engine.Hash(Engine.Resource("xinput1_3.dll")))=="0.2.1","Current build");
            string start="ArkSplitscreen loaded into ShooterGame.exe\n",join="[0] 2 local player(s)\nP1 viewport:\nP2 viewport:\n";
            Check(Engine.CameraReport(start+join).Contains("Both viewports"),"Views not detected");
            Check(!Engine.CameraReport(start+join+start).Contains("Both viewports"),"Stale views");
            Check(!Engine.CameraReport(start+join+"[1] 1 local player(s)").Contains("Both viewports"),"Stale join");
            Check(!Engine.CameraReport(start+join+"ClientGuard: unsupported").Contains("Both viewports"),"Wrong build");
            Check(!I18n.Message("Проверено").Contains("Проверено"),"EN message");
            I18n.Code="ru";
            Check(I18n.Message("Проверено")=="Проверено","RU message");
            Check(GraphicsPack.Hashes().Count==53,"Graphics manifest");
            Console.WriteLine("PASS {0} offline setup checks",passed);
        }
    }
}
