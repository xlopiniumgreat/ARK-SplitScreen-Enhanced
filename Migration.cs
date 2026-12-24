using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ArkSetup
{
    internal static partial class Engine
    {
        internal const string Previous="64958D4655D3ADD0C4AE4BCF8207B09EBAE077EEA15EE15A52DCDBF37BE51769";
        internal const string Release020="87584D094829B4CFDDA88E2ADC4AFA5441B59661854BE6E55A71EB35924D99E9";
        internal const string ManualFogFix="3E02D4C5D060C37A6300D926C16429EEDE4BE19E8321CB604E72CB790C7E8E9C";
        // Exact shipping binaries only. Do not infer identity from file names or version strings.
        internal static string KnownManual(string digest)
        {
            switch(digest)
            {
                case "3EF2F6E6A7B244A8528F9A76E2FF02602FE5680565791F31B7D63C6FF035076E": return "ArkSplitscreen v1.0";
                case "F5050E1C80A7F3C9F80E9A142DB3F1AFA7BE8957A09636F970EAF388B0A4AC43": return "20261220.2";
                case "3484A5A836D7988313C0261E41B2FD835DAF3B4715CEFC9945FB40C608599414": return "20261222.2";
                case "82501873C994C19A4126A4F8D766BDCF46EFA8A5E1A566D4342E8B217B670B62": return "20261222.3";
                case Release020: return "0.2.0";
                case ManualFogFix: return "20261225.1";
                case Previous: return "0.1.0";
            }
            return digest==Hash(Resource(Dll)) ? "0.2.1" : null;
        }
        static void ReadManual(string home, Record r)
        {
            r.Input=Disk.Read(Disk.PathIn(home,Bin+Dll),Limit);
            r.ManualDll=Hash(r.Input);
            if(KnownManual(r.ManualDll)==null)
                throw new InvalidDataException("XInput отсутствует или DLL неизвестна. Импорт и перезапись заблокированы.");
            r.Preset=Disk.Read(Disk.PathIn(home,Bin+Settings),Limit);
            r.ManualIni=Hash(r.Preset);
            ImportedPreset(r.Preset);
        }

        // Only add missing Enhanced keys to a single unambiguous Settings section.
        // Preserve the original bytes separately even if no configuration change is needed.
        internal static byte[] ImportedPreset(byte[] raw)
        {
            if(raw==null)return Resource(Settings);
            string invalid="Проверить [Settings] не удалось. Нужен один раздел и SeparateTransferProfiles=1.";
            Encoding enc;
            int bom;
            if(raw.Length>=2 && raw[0]==255 && raw[1]==254){enc=new UnicodeEncoding(false,true,true);bom=2;}
            else if(raw.Length>=3 && raw[0]==239 && raw[1]==187 && raw[2]==191){enc=Disk.Utf8;bom=3;}
            else {enc=Encoding.GetEncoding(28591);bom=0;}
            string text=enc.GetString(raw,bom,raw.Length-bom);
            if(text.IndexOf('\0')>=0)throw new InvalidDataException(invalid);
            var lines=Regex.Split(text,@"(\r\n|\r|\n)");
            int header=-1;
            var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool active=false;
            for(int i=0;i<lines.Length;i+=2)
            {
                var line=lines[i].Split(';')[0].Trim();
                if(line.StartsWith("["))
                {
                    active=line.Equals("[Settings]",StringComparison.OrdinalIgnoreCase);
                    if(active){if(header!=-1)throw new InvalidDataException(invalid);header=i;}
                    continue;
                }
                if(!active)continue;
                int eq=line.IndexOf('=');
                if(eq<=0)continue;
                string key=line.Substring(0,eq).Trim();
                if(!seen.Add(key) || (key.Equals("SeparateTransferProfiles",StringComparison.OrdinalIgnoreCase) &&
                    line.Substring(eq+1).Trim()!="1"))throw new InvalidDataException(invalid);
            }
            if(header<0)throw new InvalidDataException(invalid);
            string newline=header+1<lines.Length ? lines[header+1] : "\r\n";
            var additions=new StringBuilder();
            foreach(string item in new[]{"SeparateTransferProfiles=1","SkipTransferIntro=1","FixFogTexture=1","FixCaveReflections=1",
                "PreserveOutsideDaylight=1","CaveExposureBias=2.0","SwapGamepads=1","VerticalSplit=1","IndependentInventoryInput=1"})
                if(!seen.Contains(item.Split('=')[0]))additions.Append(newline).Append(item);
            if(additions.Length==0)return raw;
            lines[header]+=additions.ToString();
            byte[] updated=enc.GetBytes(String.Concat(lines));
            if(updated.Length+bom>Limit)throw new InvalidDataException(invalid);
            var result=new byte[updated.Length+bom];
            Buffer.BlockCopy(raw,0,result,0,bom);
            Buffer.BlockCopy(updated,0,result,bom,updated.Length);
            return result;
        }
    }
}
