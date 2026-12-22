using System;
using System.IO;
using System.Windows.Forms;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

[assembly: AssemblyTitle("ARK SplitScreen Enhanced — Setup")]
[assembly: AssemblyProduct("ARK SplitScreen Enhanced")]
[assembly: AssemblyDescription("Local split-screen installer for ARK Survival Evolved, Steam Win64 358.26")]
[assembly: AssemblyVersion("0.2.0.0")]
[assembly: AssemblyFileVersion("0.2.0.0")]

namespace ArkSetup
{
    internal static class Program
    {
        static string FindSteam()
        {
            try
            {
                string s=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath","") as string;
                if(String.IsNullOrEmpty(s))return "";
                var v=Path.Combine(s,"steamapps","libraryfolders.vdf");
                string config=File.Exists(v)?File.ReadAllText(v):"";
                foreach(Match m in Regex.Matches(config,"\"path\"\\s*\"([^\"]+)\"",RegexOptions.IgnoreCase))
                {
                    var path=Path.Combine(m.Groups[1].Value.Replace(@"\\",@"\"),"steamapps","common","ARK");
                    if(File.Exists(Path.Combine(path,@"ShooterGame\Binaries\Win64\ShooterGame.exe")))return path;
                }
                var fallback=Path.Combine(s,"steamapps","common","ARK");
                if(Directory.Exists(fallback))return fallback;
            } catch {}
            return "";
        }

        [STAThread]
        static int Main(string[] args)
        {
            string root=null,action=null,packages=null;
            bool accept=false, import=false;
            try
            {
                if (args.Length != 0)
                {
                    Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true});
                    Console.SetError(new StreamWriter(Console.OpenStandardError(),new UTF8Encoding(false)){AutoFlush=true});
                }
                for(int i=0;i<args.Length;i++)
                {
                    if(args[i]!="--accept-hsf" && args[i]!="--accept-import" && i+1==args.Length)
                        throw new ArgumentException("Для параметра требуется значение: "+args[i]);
                    switch(args[i])
                    {
                        case "--game":root=args[++i];break;
                        case "--action":action=args[++i];break;
                        case "--packages":packages=args[++i];break;
                        case "--accept-hsf":accept=true;break;
                        case "--accept-import":import=true;break;
                        case "--lang":
                            string language=args[++i].ToLowerInvariant();
                            if(language!="en" && language!="ru")throw new ArgumentException("--lang en | ru");
                            I18n.English=language=="en";break;
                        default:throw new ArgumentException("--game, --action, --packages, --lang, --accept-hsf, --accept-import");
                    }
                }
                if(action==null)
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.Run(new SetupWindow(root??FindSteam(),packages));
                    return 0;
                }
                if(String.IsNullOrWhiteSpace(root))throw new ArgumentException("Укажите --game и полный путь.");
                if(action=="hsf" && !accept)throw new ArgumentException("Прочитайте условия HSF и укажите --accept-hsf.");
                if(action=="import" && !import)throw new ArgumentException(I18n.T("Для импорта нужна опция --accept-import.","Use --accept-import to confirm the manual installation import."));
                var result=Engine.Run(root,action,packages,(n,message)=>Console.WriteLine("{0}% {1}",n,I18n.Message(message)));
                Console.WriteLine(I18n.Message(result));
                return 0;
            }
            catch(Exception e)
            {
                if(args.Length==0) MessageBox.Show(I18n.Message(e.Message),"ARK SplitScreen Enhanced",MessageBoxButtons.OK,MessageBoxIcon.Error);
                else Console.Error.WriteLine(I18n.Message(e.Message));
                return 1;
            }
        }
    }
}
