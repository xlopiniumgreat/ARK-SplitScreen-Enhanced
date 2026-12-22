using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;

namespace ArkSetup
{
    internal static partial class Engine
    {
        [DllImport("xinput1_4.dll", ExactSpelling=true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint XInputGetState(uint slot,[Out] byte[] state);

        static string Gamepads()
        {
            try
            {
                int count=0;
                for(uint i=0;i<4;i++)if(XInputGetState(i,new byte[16])==0)count++;
                return "XInput · "+count+(count<2 ? I18n.T(" · подключите два геймпада"," · connect two controllers") : "");
            }
            catch(DllNotFoundException){return "XInput · "+I18n.T("недоступен","unavailable");}
            catch(EntryPointNotFoundException){return "XInput · "+I18n.T("недоступен","unavailable");}
        }

        static string ReadTail(string path)
        {
            using(var fs=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
            {
                int count=(int)Math.Min(524288L,fs.Length);
                fs.Seek(-count,SeekOrigin.End);
                var data=new byte[count];
                int got=0,n;
                while(got<count && (n=fs.Read(data,got,count-got))!=0)got+=n;
                return Encoding.UTF8.GetString(data,0,got);
            }
        }

        internal static string CameraReport(string tail)
        {
            int start=tail.LastIndexOf("ArkSplitscreen loaded into ShooterGame.exe",StringComparison.Ordinal);
            if(start<0 || tail.LastIndexOf("ClientGuard: unsupported",StringComparison.Ordinal)>start)
                return I18n.T("Нет свежих данных о камерах.","No recent camera data.");
            string session=tail.Substring(start);
            var count=Regex.Matches(session,@"\] (\d) local player\(s\)");
            if(count.Count>0)
            {
                var last=count[count.Count-1];
                var views=session.Substring(last.Index);
                if(last.Groups[1].Value=="2" && views.Contains("P1 viewport:") && views.Contains("P2 viewport:"))
                    return I18n.T("В журнале последнего запуска есть обе камеры.","Both viewports were recorded on the last launch.");
                if(last.Groups[1].Value=="1")
                    return I18n.T("Последняя запись для одного игрока. Для входа P2 нажмите Menu или Start.",
                        "Last recorded player count is one. Press Menu or Start to join as P2.");
            }
            return I18n.T("Обе камеры пока не подтверждены.","Two viewports have not been confirmed yet.");
        }

        static string Diagnose(string path,Action<int,string> progress)
        {
            var sb=new StringBuilder("ARK SplitScreen Enhanced 0.2.0\r\n");
            progress(15,I18n.T("Диагностика без записи","Running read-only checks"));
            var scan=Inspect(path);
            sb.AppendLine(I18n.Message(scan.Platform)).AppendLine(I18n.Message(scan.Gpu)).AppendLine(Gamepads());
            if(!scan.Supported)
            {
                sb.AppendLine(I18n.Message(scan.Hint));
                return sb.ToString();
            }
            var home=Resolve(scan.Root);
            try { RequireClosed(); }
            catch(IOException e){sb.AppendLine(I18n.Message(e.Message));}
            bool managed=scan.Installed!="none";
            string profile=scan.Manual?I18n.T("ручная установка","manual"):!managed?I18n.T("не установлен","not installed"):
                scan.Installed=="hsf"?"SplitScreen + HSF":"SplitScreen";
            sb.AppendLine((managed ? I18n.T("Профиль · ","Profile · ") : "SplitScreen · ")+profile+" "+scan.Version);
            if(scan.Manual || scan.Upgrade)sb.AppendLine(I18n.Message(scan.Hint));
            try
            {
                bool split=EngineIni.Enabled(Disk.Read(Disk.PathIn(home,Ini),Limit));
                sb.AppendLine("bUseSplitscreen="+split);
                if(managed)
                {
                    var verified=Execute(path,"verify",null,delegate{});
                    sb.AppendLine(I18n.Message(verified));
                }
            }
            catch(Exception e){sb.AppendLine(I18n.T("Проверка файлов · ","File check · ")+I18n.Message(e.Message));}
            progress(75,I18n.T("Проверка графики и журналов","Checking graphics and logs"));
            if(scan.Installed!="hsf")
            {
                bool external=File.Exists(Disk.PathIn(home,Bin+"hsf.addon64")) || File.Exists(Disk.PathIn(home,Bin+"dxgi.dll"));
                sb.AppendLine(external?I18n.T("HSF / DXGI · файлы вне управления мастера.","HSF / DXGI · unmanaged files detected."):
                    I18n.T("HSF · не установлен мастером.","HSF · not installed by setup."));
            }
            if(!scan.Rtx)sb.AppendLine(I18n.T("Для HSF нужна NVIDIA RTX.","HSF requires an NVIDIA RTX GPU."));
            var log=Disk.PathIn(home,Bin+"ArkSplitscreen.log");
            try
            {
                bool recent=File.Exists(log) && (!managed || File.GetLastWriteTimeUtc(log)>=File.GetLastWriteTimeUtc(Disk.PathIn(home,Disk.Receipt)));
                sb.AppendLine(CameraReport(recent?ReadTail(log):""));
            }
            catch(IOException){sb.AppendLine(I18n.T("Журнал занят.","Log is busy."));}
            catch(UnauthorizedAccessException){sb.AppendLine(I18n.T("Нет доступа к журналу.","Cannot access the log."));}
            if(scan.Installed=="hsf")sb.AppendLine(I18n.T("После Alt+Tab вернитесь в ARK и проверьте ×2 в активном окне.",
                "After Alt+Tab, switch back to ARK and check 2× in the active window."));
            progress(100,I18n.T("Готово","Done"));
            return sb.ToString().TrimEnd();
        }
    }
}
