using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;

namespace ArkSetup
{
    // All paths here are relative to the verified ShooterGame. Only shipped paths reach Change.
    internal static class Disk
    {
        internal static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        internal const string NoFile = "-";
        internal const string Store = "ARK-SplitScreen-Backup";
        internal const string Receipt = Store + @"\current.txt";
        internal const string Pending = Store + @"\unfinished.txt";
        internal static string Local(string raw)
        {
            if (String.IsNullOrWhiteSpace(raw)) throw new InvalidDataException("Выберите папку ARK.");
            string s = raw.Trim().Trim('"').Replace('/','\\');
            if (s.Length < 3 || !Char.IsLetter(s[0]) || s[1] != ':' || s[2] != '\\' ||
                s.Substring(2).Contains(":") || s.Split('\\').Any(t=>t.EndsWith(".") || t.EndsWith(" ")))
                throw new InvalidDataException("Выберите абсолютный путь на локальном диске.");
            string full = Path.GetFullPath(s);
            if (new DriveInfo(Path.GetPathRoot(full)).DriveType != DriveType.Fixed)
                throw new InvalidDataException("Установка поддерживается только на локальном диске.");
            full = full.TrimEnd('\\');
            if (full.Length < 4) throw new InvalidDataException("Нужна папка ARK, а не корень диска.");
            return full;
        }

        internal static string Safe(string path)
        {
            if (path.Length >= 249) throw new IOException("Слишком длинный путь. Выберите более короткий путь к игре.");
            for (var p = path; p != null; p = Path.GetDirectoryName(p))
            {
                FileAttributes a;
                try { a = File.GetAttributes(p); }
                catch (FileNotFoundException) { continue; }
                catch (DirectoryNotFoundException) { continue; }
                if ((a & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("В пути установки обнаружена ссылка: " + Path.GetFileName(p));
            }
            return path;
        }

        internal static string PathIn(string home, string sub)
        {
            if (String.IsNullOrEmpty(sub) || sub.IndexOf(':') >= 0 || Path.IsPathRooted(sub) ||
                sub.Split('\\','/').Any(p=>String.IsNullOrWhiteSpace(p) || p.EndsWith(".") || p.EndsWith(" ")))
                throw new InvalidDataException("Некорректный путь в пакете.");
            string path = Path.GetFullPath(Path.Combine(home, sub));
            if (!path.StartsWith(home + "\\", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Недопустимый путь за пределами каталога.");
            return Safe(path);
        }
        internal static byte[] Read(string path, int limit)
        {
            Safe(path);
            if (Directory.Exists(path)) throw new IOException("Вместо файла найдена папка: " + Path.GetFileName(path));
            if (!File.Exists(path)) return null;
            if (new FileInfo(path).Length > limit) throw new InvalidDataException("Неожиданный размер файла " + Path.GetFileName(path));
            return File.ReadAllBytes(path);
        }
        internal static string Digest(string path)
        {
            Safe(path);
            if (Directory.Exists(path)) throw new IOException("Конфликт имён: " + Path.GetFileName(path));
            if (!File.Exists(path)) return NoFile;
            using (var alg = SHA256.Create())
            using (var stream = new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
                return BitConverter.ToString(alg.ComputeHash(stream)).Replace("-","");
        }
        internal static void WriteNew(string path, byte[] bytes)
        {
            Safe(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var stream = new FileStream(Safe(path),FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                stream.Write(bytes,0,bytes.Length);
                stream.Flush(true);
            }
        }
    }

    // Stage on the target volume. Existing files are moved or atomically replaced.
    // Keep originals in numbered backups. A new process never replays paths from an untrusted log.
    internal sealed class Batch
    {
        internal sealed class Change
        {
            public string Item, Prior, Next, Backup, Stage;
            public byte[] Bytes;
        }
        readonly string home;
        readonly List<Change> changes = new List<Change>();
        readonly List<string> dirs = new List<string>();
        public readonly string Id = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss",System.Globalization.CultureInfo.InvariantCulture)
                                  + "-" + Guid.NewGuid().ToString("N").Substring(0,8);
        public string Folder { get { return Disk.PathIn(home, Disk.Store + "\\" + Id); } }
        public Batch(string root) { home=root; }
        public void Add(string sub, string prior, byte[] bytes)
        {
            string next = Engine.Hash(bytes);
            if (prior==next) return;
            if (changes.Any(x=>String.Equals(x.Item,sub,StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("Повтор операции: "+sub);
            changes.Add(new Change{Item=sub, Prior=prior, Next=next, Bytes=bytes});
        }
        string Dest(Change c) { return Disk.PathIn(home,c.Item); }
        void Check(Change c)
        {
            if (Disk.Digest(Dest(c))!=c.Prior)
                throw new IOException("Файл изменился во время проверки: "+c.Item);
        }
        public string Commit(Action<int,string> progress)
        {
            if (changes.Count==0) return null;
            Engine.RequireClosed();
            string folder = Folder, pending=Disk.PathIn(home,Disk.Pending);
            var needed = changes.Sum(x=> x.Bytes==null?0L:x.Bytes.LongLength) + 8388608L;
            if (new DriveInfo(Path.GetPathRoot(home)).AvailableFreeSpace < needed)
                throw new IOException("Недостаточно места для безопасной установки.");
            if (Directory.Exists(folder)) throw new IOException("Папка транзакции уже существует.");
            progress(65,"Подготовка файлов и резервной копии");
            var log=new StringBuilder("file\tbefore\tinstalled\tbackup\r\n");
            int n=0;
            foreach (var c in changes)
            {
                Check(c);
                string num=(++n).ToString("000");
                c.Backup=Disk.PathIn(folder,num+".bak");
                c.Stage=Disk.PathIn(folder,num+".new");
                if(c.Bytes!=null)
                {
                    Disk.WriteNew(c.Stage,c.Bytes);
                    if(Disk.Digest(c.Stage)!=c.Next) throw new IOException("Ошибка записи: "+c.Item);
                }
                log.AppendLine(c.Item+"\t"+c.Prior+"\t"+c.Next+"\t"+(c.Prior==Disk.NoFile?"-":num+".bak"));
            }
            Disk.WriteNew(Disk.PathIn(folder,"changes.tsv"),Disk.Utf8.GetBytes(log.ToString()));
            var done=new Stack<Change>();
            Disk.WriteNew(pending,Disk.Utf8.GetBytes(Id));
            try
            {
                foreach(var c in changes)
                {
                    if(done.Count%8==0 || c.Item==Disk.Receipt) Engine.RequireClosed();
                    var path=Dest(c);
                    progress(72+(22*done.Count)/changes.Count,"Применение изменений · "+(done.Count+1)+" / "+changes.Count);
                    var dir=Path.GetDirectoryName(path);
                    if (!Directory.Exists(dir)) { Directory.CreateDirectory(dir); dirs.Add(dir); }
                    Check(c);
                    if(c.Bytes==null) File.Move(path,c.Backup);
                    else if(c.Prior==Disk.NoFile) File.Move(c.Stage,path);
                    else File.Replace(c.Stage,path,c.Backup);
                    done.Push(c);
                    if(Disk.Digest(path)!=c.Next || Disk.Digest(c.Backup)!=c.Prior)
                        throw new IOException("Файл не прошёл итоговую проверку: "+c.Item);
                }
                File.Move(pending, Disk.PathIn(folder,"complete.txt"));
            }
            catch(Exception e)
            {
                bool bad=false;
                foreach(var c in done)
                {
                    try
                    {
                        string path=Dest(c);
                        if(Disk.Digest(path)!=c.Next || Disk.Digest(c.Backup)!=c.Prior)
                        {bad=true;continue;}
                        if(c.Prior==Disk.NoFile) File.Move(path,c.Stage);
                        else if(c.Next==Disk.NoFile) File.Move(c.Backup,path);
                        else File.Replace(c.Backup,path,c.Stage);
                        if(Disk.Digest(path)!=c.Prior) bad=true;
                    }
                    catch { bad=true; }
                }
                foreach(string dir in dirs.AsEnumerable().Reverse())
                    try{Directory.Delete(Disk.Safe(dir),false);}catch{}
                if(!bad) File.Move(pending,Disk.PathIn(folder,"rolled-back.txt"));
                throw new IOException((bad?"Неполный откат, не запускайте игру. Резервная копия: "+folder:
                    "Изменения отменены.")+" "+e.Message,e);
            }
            return folder;
        }
    }
}
