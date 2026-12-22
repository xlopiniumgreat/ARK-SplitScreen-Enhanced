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
        public static void Main()
        {
            I18n.English=true;
            var clean=Engine.ImportedPreset(null);
            Check(clean.Length>0,"No preset");
            Check(clean.SequenceEqual(Engine.ImportedPreset(clean)),"Idempotent preset");
            foreach(string nl in new[]{"\r\n","\n","\r"})
            foreach(var encoding in new Encoding[]{new UTF8Encoding(true), Encoding.Unicode, Encoding.GetEncoding(1251)})
            {
                string text="[Settings]"+nl+"; Тест"+nl+"SwapGamepads=0"+nl+"[Other]"+nl+"A=1";
                byte[] original=encoding.GetPreamble().Concat(encoding.GetBytes(text)).ToArray();
                var result=Engine.ImportedPreset(original);
                var decoded=encoding.GetString(result);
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
            Check(Engine.KnownManual(Engine.Hash(Engine.Resource("xinput1_3.dll")))=="0.2.0","Current build");
            string start="ArkSplitscreen loaded into ShooterGame.exe\n",join="[0] 2 local player(s)\nP1 viewport:\nP2 viewport:\n";
            Check(Engine.CameraReport(start+join).Contains("Both viewports"),"Views not detected");
            Check(!Engine.CameraReport(start+join+start).Contains("Both viewports"),"Stale views");
            Check(!Engine.CameraReport(start+join+"[1] 1 local player(s)").Contains("Both viewports"),"Stale join");
            Check(!Engine.CameraReport(start+join+"ClientGuard: unsupported").Contains("Both viewports"),"Wrong build");
            Check(!I18n.Message("Проверено").Contains("Проверено"),"EN message");
            I18n.English=false;
            Check(I18n.Message("Проверено")=="Проверено","RU message");
            Check(GraphicsPack.Hashes().Count==53,"Graphics manifest");
            Console.WriteLine("PASS {0} offline setup checks",passed);
        }
    }
}
