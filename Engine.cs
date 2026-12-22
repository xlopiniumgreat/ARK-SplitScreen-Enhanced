using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Management;
using System.Threading;

namespace ArkSetup
{
    internal sealed class Scan
    {
        public string Root="",Platform="Клиент не выбран",Gpu="",Installed="none",Hint="";
        public bool Supported, Rtx, Manual, Upgrade;
        public string Version="";
    }

    internal static partial class Engine
    {
        internal const string GameSha="9BC401417A776C5244A1B0B3255DC3AF4A9D73E3F5C1BA96228FBE3FB1A43477";
        const string Bin=@"Binaries\Win64\";
        const string Ini=@"Saved\Config\WindowsNoEditor\Engine.ini";
        const string Dll="xinput1_3.dll";
        const string Settings="ArkSplitscreen.ini";
        const string Client=Bin+"ShooterGame.exe";
        const int Limit=4194304;
        static readonly string[] Editable={Settings,"HSF.ini","ReShade.ini","ReShadePreset.ini"};
        static readonly Lazy<string> Gpu=new Lazy<string>(FindGpu);

        internal static byte[] Resource(string name)
        {
            using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using(var m=new MemoryStream())
            {
                if(src==null) throw new InvalidDataException("Нет ресурса комплекта: "+name);
                src.CopyTo(m); return m.ToArray();
            }
        }
        internal static string Hash(byte[] data)
        {
            if(data==null) return Disk.NoFile;
            using(var a=SHA256.Create()) return BitConverter.ToString(a.ComputeHash(data)).Replace("-","");
        }
        static string FindGpu()
        {
            try
            {
                using(var query=new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
                {
                    var all=new List<string>();
                    using(var result=query.Get())
                        foreach(ManagementObject card in result)
                            using(card) all.Add((string)card["Name"]??"");
                    return all.FirstOrDefault(IsRtx)??all.FirstOrDefault()??"Не определена";
                }
            }
            catch {return "Не удалось определить видеокарту";}
        }
        static bool IsRtx(string name)
        {
            return Regex.IsMatch(name,@"\bNVIDIA\b.*\bRTX\s*(?:[2345]\d{3}|A\d{3,4}|PRO\s*\d{3,4})\b",RegexOptions.IgnoreCase);
        }
        internal static void RequireClosed()
        {
            foreach(var name in new[]{"ShooterGame","ShooterGame_BE","ShooterGameServer","hsf-dlssg-helper64","hsf-monitor"})
            {
                var pp=Process.GetProcessesByName(name);
                foreach(var p in pp) p.Dispose();
                if(pp.Length!=0) throw new IOException("Закройте ARK и HSF перед установкой ("+name+").");
            }
        }

        static string Resolve(string raw)
        {
            string p=Disk.Safe(Disk.Local(raw));
            if(String.Equals(Path.GetFileName(p),"ShooterGame.exe",StringComparison.OrdinalIgnoreCase)) p=Path.GetDirectoryName(p);
            if(!Directory.Exists(p)) throw new DirectoryNotFoundException("Папка игры не найдена.");
            if(p.EndsWith(@"\ShooterGame\Binaries\Win64",StringComparison.OrdinalIgnoreCase)) p=Path.GetDirectoryName(Path.GetDirectoryName(p));
            if(!p.EndsWith(@"\ShooterGame",StringComparison.OrdinalIgnoreCase)) p=Disk.PathIn(p,"ShooterGame");
            if(!File.Exists(Disk.PathIn(p,Client))) throw new FileNotFoundException("Укажите ARK, ShooterGame, Win64 или ShooterGame.exe.");
            if(!File.Exists(Disk.PathIn(p,"ShooterGame.uproject")) || !Directory.Exists(Path.Combine(p,"Content")))
                throw new InvalidDataException("Не найдены ресурсы игры и ShooterGame.uproject.");
            return p;
        }
        static bool IsSteam(string root)
        {
            string parent=Path.GetDirectoryName(root);
            return parent!=null && parent.EndsWith(@"\steamapps\common",StringComparison.OrdinalIgnoreCase);
        }
        static void Validate(string home)
        {
            if(Directory.Exists(Path.Combine(Path.GetDirectoryName(home),".egstore")))
                throw new InvalidDataException("Клиент Epic Games пока не поддерживается.");
            string path=Disk.PathIn(home,Client);
            if(new FileInfo(path).Length!=80346664 || Disk.Digest(path)!=GameSha)
                throw new InvalidDataException("Неизвестный клиент. Поддерживается только Steam Win64 PreAquatica 358.26.");
            if(File.Exists(Disk.PathIn(home,Disk.Pending)))
                throw new InvalidDataException("Прервана операция. Не запускайте игру. Проверьте ARK-SplitScreen-Backup и unfinished.txt.");
            Disk.PathIn(home,Ini);
            Disk.PathIn(home,Disk.Store+@"\20000101-000000-01234567\engine.original");
            Disk.PathIn(home,Bin+@"reshade-shaders\Shaders\MartysMods\mmx_colorspaces.fxh");
        }

        sealed class Record
        {
            public string Mode="none", Id, Original, InstalledDll, ManualDll=Disk.NoFile, ManualIni=Disk.NoFile;
            public bool Legacy;
            public byte[] Raw, Baseline, Input, Preset;
            public string OriginalFile(string name){return Disk.Store+"\\"+Id+"\\"+name+".original";}
            public byte[] ToBytes(string mode)
            {
                return Disk.Utf8.GetBytes(String.Join("\n","ARK-SSE/2",mode,Id,Original,Hash(Resource(Dll)),ManualDll,ManualIni,"0.2.0",""));
            }
            public static Record ReadAt(string home)
            {
                var r=new Record();
                r.Raw=Disk.Read(Disk.PathIn(home,Disk.Receipt),1024);
                if(r.Raw==null) return r;
                string[] f=Disk.Utf8.GetString(r.Raw).Split('\n');
                r.Legacy=f.Length==6 && f[0]=="ARK-SSE/1" && f[5]=="" && f[4]==Previous;
                bool current=f.Length==9 && f[0]=="ARK-SSE/2" && f[8]=="" && f[7]=="0.2.0" && f[4]==Hash(Resource(Dll));
                if((!current && !r.Legacy) || (f[1]!="hsf" && f[1]!="split") ||
                    !Regex.IsMatch(f[2],@"\A[0-9]{8}-[0-9]{6}-[a-f0-9]{8}\z"))
                    throw new InvalidDataException("Другая или повреждённая установка. Используйте её исходный установщик.");
                r.Mode=f[1];r.Id=f[2];r.Original=f[3];r.InstalledDll=f[4];
                r.Baseline=Disk.Read(Disk.PathIn(home,r.OriginalFile("engine")),Limit);
                if(Hash(r.Baseline)!=r.Original) throw new InvalidDataException("Резервная копия Engine.ini не прошла проверку.");
                if(current)
                {
                    r.ManualDll=f[5];r.ManualIni=f[6];
                    r.Input=Disk.Read(Disk.PathIn(home,r.OriginalFile("input")),Limit);
                    r.Preset=Disk.Read(Disk.PathIn(home,r.OriginalFile("settings")),Limit);
                    if(Hash(r.Input)!=r.ManualDll || Hash(r.Preset)!=r.ManualIni ||
                        (r.Input==null ? r.Preset!=null : KnownManual(r.ManualDll)==null))
                        throw new InvalidDataException(I18n.T("Повреждена резервная копия ручной установки.","Manual installation backup did not pass validation."));
                }
                return r;
            }
        }

        public static Scan Inspect(string path)
        {
            var scan=new Scan{Root=path??"",Gpu=Gpu.Value};
            scan.Rtx=IsRtx(scan.Gpu);
            if(String.IsNullOrWhiteSpace(path)) {scan.Hint="Выберите каталог игры для проверки.";return scan;}
            try{
                string home=Resolve(path);
                scan.Root=Path.GetDirectoryName(home);
                scan.Platform="Неизвестный клиент";
                Validate(home);
                scan.Platform=IsSteam(scan.Root)?"Steam · 358.26":"Копия · 358.26";
                var r=Record.ReadAt(home);
                scan.Installed=r.Mode;
                scan.Upgrade=r.Legacy;
                if(r.Mode!="none")scan.Version=r.Legacy?"0.1.0":"0.2.0";
                if(r.Mode=="none" && (File.Exists(Disk.PathIn(home,Bin+Dll))||File.Exists(Disk.PathIn(home,Bin+Settings))))
                {
                    ReadManual(home,r);
                    scan.Manual=true;scan.Supported=true;scan.Version=KnownManual(r.ManualDll);
                    scan.Hint=I18n.T("Доступен импорт с резервной копией. Сторонняя графика сохранится.","Import with backup is available. Third-party graphics files will stay in place.");
                    return scan;
                }
                scan.Supported=true;
                scan.Hint= r.Legacy?I18n.T("Доступно обновление 0.1.0 → 0.2.0.","Update available from 0.1.0 to 0.2.0."):
                  r.Mode=="none"?"Клиент проверен. Мод не установлен.":(r.Mode=="split"?"Установлен SplitScreen.":"Установлен SplitScreen + HSF.");
            }catch(Exception e){scan.Hint=e.Message;}
            return scan;
        }

        static Dictionary<string,byte[]> Core()
        {
            return new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase)
            {
                {Dll,Resource(Dll)}, {Settings,Resource(Settings)},
                {@"licenses\ArkSplitscreen-LICENSE.txt",Resource("SplitScreen-LICENSE.txt")}
            };
        }
        static Dictionary<string,byte[]> Preferences()
        {
            return new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase)
            {
                {"ReShade.ini",Resource("ReShade.ini")},{"ReShadePreset.ini",Resource("ReShadePreset.ini")}
            };
        }
        static Dictionary<string,string> Files(string mode)
        {
            var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            if(mode=="none")return map;
            foreach(var p in Core()) map.Add(p.Key,Hash(p.Value));
            if(mode=="hsf")
            {
                foreach(var p in GraphicsPack.Hashes()) map.Add(p.Key,p.Value);
                foreach(var p in Preferences()) map.Add(p.Key,Hash(p.Value));
            }
            return map;
        }
        static void RequireNoMixedMods(string home,string old,string target)
        {
            if (target!="hsf") return;
            foreach(var file in new[]{"version.dll","d3d11.dll","d3d9.dll","ReShade64.dll","hsf.addon32"})
                if(File.Exists(Disk.PathIn(home,Bin+file)))
                    throw new IOException("Проверьте конфликт с графическим модом: "+file+". Установка HSF остановлена.");
            string dir=Disk.PathIn(home,Bin.TrimEnd('\\'));
            if(Directory.EnumerateFiles(dir).Any(f=>
                 (String.Equals(Path.GetExtension(f),".addon64",StringComparison.OrdinalIgnoreCase) ||
                  String.Equals(Path.GetExtension(f),".addon",StringComparison.OrdinalIgnoreCase)) &&
                 (old!="hsf" || !String.Equals(Path.GetFileName(f),"hsf.addon64",StringComparison.OrdinalIgnoreCase)))
                || Directory.Exists(Disk.PathIn(home,Bin+@"HSF_streamline\mods")))
                throw new IOException("Обнаружены сторонние дополнения. Для HSF нужна чистая конфигурация ReShade.");
        }
        static void CheckConfig(string home, string key)
        {
            if(key!=Settings) return;
            var raw=Disk.Read(Disk.PathIn(home,Bin+key),Limit);
            if(raw==null)return;
            bool inSettings=false,enabled=false;
            int seen=0,sections=0;
            using (var reader = new StreamReader(new MemoryStream(raw),Encoding.UTF8,true))
            {
                string line;
                while((line=reader.ReadLine())!=null)
                {
                    line=line.Split(';')[0].Trim();
                    if(line.StartsWith("["))
                    {
                        inSettings=String.Equals(line,"[Settings]",StringComparison.OrdinalIgnoreCase);
                        if(inSettings) sections++;
                    }
                    else if(inSettings)
                    {
                        int eq=line.IndexOf('=');
                        if(eq<0 || !String.Equals(line.Substring(0,eq).Trim(),"SeparateTransferProfiles",StringComparison.OrdinalIgnoreCase))continue;
                        seen++;
                        enabled=line.Substring(eq+1).Trim()=="1";
                    }
                }
            }
            if(!enabled || seen!=1 || sections!=1)
                throw new InvalidDataException("Проверьте SeparateTransferProfiles в ArkSplitscreen.ini. Переносы при отключённой изоляции опасны.");
        }
        // A working file set and an active DLSS-G presenter are independent.
        // Only report measured samples in the current HSF log, never the requested multiplier.
        static string FrameReport(string home)
        {
            const string empty="HSF пока без замеров. Откройте мир в окне без рамки, оставьте игру активной на минуту и проверьте снова.";
            try
            {
                var path=Disk.PathIn(home,Bin+"HSF.log");
                if(!File.Exists(path) || File.GetLastWriteTimeUtc(path)<File.GetLastWriteTimeUtc(Disk.PathIn(home,Disk.Receipt)))return empty;
                string tail=ReadTail(path);
                var samples=Regex.Matches(tail,@"(?m)^(\d{2}:\d{2}:\d{2})\.\d{3} \[HSF\] game presents [0-9.]{1,10}/s; DLSS-G presenter: real ([0-9.]{1,10})/s, shown ([0-9.]{1,10})/s \(x([0-9.]{1,6}), [^)\r\n]{1,80}\), generating (yes|no),");
                if(samples.Count==0)return empty;
                var last=samples[samples.Count-1];
                var active=samples.Cast<Match>().LastOrDefault(m=>m.Groups[5].Value=="yes");
                if(active==null)return "В конце HSF.log генерация не подтверждена. Последний замер в "+last.Groups[1].Value+
                    ". Убедитесь, что окно ARK активно, и проверьте вкладку HSF в ReShade.";
                var s=active.Groups;
                return "HSF.log · "+s[1].Value+" · генерация ×"+s[4].Value+" · "+s[2].Value+" → "+s[3].Value+
                    " кадр/с."+(active==last?"":" В последнем замере генерация уже не работала.");
            }
            catch(IOException) {return "Журнал HSF недоступен. Генерация кадров не проверена.";}
            catch(UnauthorizedAccessException) {return "Нет доступа к HSF.log. Генерация кадров не проверена.";}
        }
        public static string Run(string path,string mode,string packages,Action<int,string> progress)
        {
            using(var guard=new Mutex(false,@"Local\ARK-SplitScreen-Setup-1"))
            {
                bool got=false;
                try
                {
                    try{got=guard.WaitOne(0);}catch(AbandonedMutexException){got=true;}
                    if(!got)throw new IOException("Уже выполняется другая установка.");
                    return Execute(path,mode,packages,progress);
                } finally{ if(got)guard.ReleaseMutex(); }
            }
        }
        static string Execute(string path,string mode,string packages,Action<int,string> progress)
        {
            if(mode=="diagnose")return Diagnose(path,progress);
            bool import=mode=="import";
            if(import)mode="split";
            if(!new[]{"split","hsf","verify","remove"}.Contains(mode)) throw new ArgumentException("Неизвестная операция.");
            if(mode=="hsf" && !String.IsNullOrEmpty(packages)) packages=Disk.Safe(Disk.Local(packages));
            bool verify=mode=="verify",remove=mode=="remove";
            progress(2,"Проверка SHA-256 и состояния клиента");
            var home=Resolve(path);
            Validate(home);
            if(!verify) RequireClosed();
            Record record=Record.ReadAt(home);
            bool fresh=record.Mode=="none";
            if(import && !fresh)throw new IOException(I18n.T("Установка уже управляется мастером.","This installation is already managed."));
            if(import) ReadManual(home,record);
            if(fresh && (verify||remove))throw new InvalidOperationException("Этот мастер здесь ещё ничего не устанавливал.");
            if(mode=="hsf" && !IsRtx(Gpu.Value))
                throw new InvalidOperationException("Не найдена поддерживаемая NVIDIA RTX. Доступен профиль SplitScreen.");
            string target=verify?record.Mode:(remove?"none":mode);
            var prior=Files(record.Mode);
            var expected=Files(target);
            if(!fresh)prior[Dll]=record.InstalledDll;
            if(verify)expected[Dll]=record.InstalledDll;
            if(import){prior.Add(Dll,record.ManualDll);prior.Add(Settings,record.ManualIni);}
            var actual=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            var ini=Disk.Read(Disk.PathIn(home,Ini),Limit);
            RequireNoMixedMods(home,record.Mode,target);
            var jobs=new Batch(home);
            var need=new List<string>();
            foreach(string k in expected.Keys.Union(prior.Keys,StringComparer.OrdinalIgnoreCase))
            {
                var file=Disk.PathIn(home,Bin+k);
                string now=Disk.Digest(file);
                actual.Add(k,now);
                if (now!=Disk.NoFile && !prior.ContainsKey(k))
                    throw new IOException("Чужой файл "+k+". Ничего не перезаписано. Выберите чистую копию или уберите конфликт вручную.");
                if(now!=Disk.NoFile && !Editable.Contains(k) && prior[k]!=now)
                    throw new IOException("Изменённый файл "+k+". Для сохранности операция остановлена.");
                if(now==Disk.NoFile && expected.ContainsKey(k)) need.Add(k);
                if(expected.ContainsKey(k) && now!=Disk.NoFile && now!=expected[k] && !Editable.Contains(k)) need.Add(k);
                if(!remove && !import) CheckConfig(home,k);
                if(import && now!=(prior.ContainsKey(k)?prior[k]:Disk.NoFile))throw new IOException("Файлы игры изменились. Повторите установку.");
            }
            if(verify)
            {
                if(need.Count>0)throw new IOException("Нет файла "+need[0]+". Повторите установку этого профиля.");
                if(!EngineIni.Enabled(ini))throw new InvalidDataException("В Engine.ini выключено разделение экрана. Повторите установку.");
                progress(100,"Проверено");
                return "Проверены файлы профиля ("+expected.Count+") и bUseSplitscreen."+
                    (target=="hsf"?"\r\n\r\n"+FrameReport(home):"");
            }
            progress(10,"Проверка совместимости компонентов");
            var bytes=Core();
            if(import)
            {
                bytes[Settings]=ImportedPreset(record.Preset);
                expected[Settings]=Hash(bytes[Settings]);
                if(actual[Settings]!=expected[Settings] && !need.Contains(Settings))need.Add(Settings);
            }
            if(target=="hsf")
            {
                foreach(var p in Preferences()) bytes.Add(p.Key,p.Value);
                if(need.Any(k=>!bytes.ContainsKey(k)))
                    foreach(var p in GraphicsPack.Get(packages,progress)) bytes.Add(p.Key,p.Value);
            }
            if(fresh){record.Id=jobs.Id;record.Original=Hash(ini);}
            var nextEngine=remove?EngineIni.Restore(ini,record.Baseline):EngineIni.Enable(ini);
            jobs.Add(Ini,Hash(ini),nextEngine);
            foreach(string k in prior.Keys.Where(k=>!expected.ContainsKey(k)))
                jobs.Add(Bin+k,actual[k],remove && k==Dll?record.Input:remove && k==Settings?record.Preset:null);
            foreach(string k in need.OrderBy(k=>k==Dll||k=="dxgi.dll"?1:0))
            {
                if(!bytes.ContainsKey(k) || Hash(bytes[k])!=expected[k]) throw new InvalidDataException("Ошибка проверки пакета: "+k);
                jobs.Add(Bin+k,actual[k],bytes[k]);
            }
            if(fresh && ini!=null)
                jobs.Add(record.OriginalFile("engine"),Disk.NoFile,ini);
            if(import)
            {
                jobs.Add(record.OriginalFile("input"),Disk.NoFile,record.Input);
                jobs.Add(record.OriginalFile("settings"),Disk.NoFile,record.Preset);
            }
            jobs.Add(Disk.Receipt,Hash(record.Raw),remove?null:record.ToBytes(target));
            progress(60,"Повторная сверка файлов");
            Validate(home);
            RequireNoMixedMods(home,record.Mode,target);
            if(Disk.Digest(Disk.PathIn(home,Ini))!=Hash(ini) || Disk.Digest(Disk.PathIn(home,Disk.Receipt))!=Hash(record.Raw))
                throw new IOException("Конфигурация изменилась во время установки.");
            foreach(var p in actual)
                if(Disk.Digest(Disk.PathIn(home,Bin+p.Key))!=p.Value) throw new IOException("Файлы игры изменились. Повторите установку.");
            string backup=jobs.Commit(progress);
            progress(100,"Готово");
            if(backup==null)return "Файлы и настройки уже в порядке.";
            string what=remove && record.Input!=null ? I18n.T("Восстановлена прежняя ручная установка.","Restored the original manual installation."):
                import?I18n.T("SplitScreen импортирован. Графические файлы оставлены на месте.","SplitScreen imported. Existing graphics files were left in place."):
                remove?"Мод удалён.":record.Legacy?I18n.T("Обновлено до 0.2.0.","Updated to 0.2.0."):(target=="hsf"?"SplitScreen + HSF установлен.":"SplitScreen установлен.");
            return what+" Копия изменений в ShooterGame\\"+Disk.Store+"\\"+jobs.Id;
        }
    }
}
