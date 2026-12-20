using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

internal static class Shortcuts {
    [DllImport("shell32.dll", CharSet=CharSet.Unicode)]
    static extern void SHChangeNotify(int action, uint flags, string item, IntPtr unused);

    static readonly string Data=Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData),"ChatGPT-Proxy");
    static readonly string Launcher=Application.ExecutablePath;
    static readonly string Installed=Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData),"Programs","ChatGPT-Proxy","ChatGPT-Proxy.exe");

    internal static bool Same(string a,string b) {
        return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);
    }

    internal static bool Stale(string target,string arguments) {
        return String.IsNullOrWhiteSpace(arguments) && !String.IsNullOrEmpty(target) &&
            Regex.IsMatch(target,@"^[a-z]:\\(?:Program Files\\)?WindowsApps\\OpenAI\.Codex_[0-9.]+_(?:x64|arm64|x86)__2p2nqsd0c76g0\\app\\ChatGPT\.exe$",RegexOptions.IgnoreCase)
            && !File.Exists(target);
    }

    internal static string Cache(string app,string folder) {
        Directory.CreateDirectory(folder);
        string file=Path.Combine(folder,"ChatGPT.ico");
        string source=Path.Combine(Path.GetDirectoryName(app),"resources","chatgpt-app-light.ico");
        byte[] bytes;
        if (File.Exists(source)) {
            bytes=File.ReadAllBytes(source);
            using(var stream=new MemoryStream(bytes))
            using(var icon=new Icon(stream)) { if(icon.Width<1) throw new InvalidDataException(); }
        } else {
            using(var icon=Icon.ExtractAssociatedIcon(app))
            using(var stream=new MemoryStream()) {
                if(icon==null) throw new InvalidDataException("无法提取应用图标");
                icon.Save(stream);
                bytes=stream.ToArray();
            }
        }
        if(File.Exists(file) && File.ReadAllBytes(file).SequenceEqual(bytes)) return file;
        string temp=Path.Combine(folder,Guid.NewGuid().ToString("N")+".tmp");
        try {
            File.WriteAllBytes(temp,bytes);
            if(File.Exists(file)) File.Replace(temp,file,null);
            else File.Move(temp,file);
        } finally { if(File.Exists(temp)) File.Delete(temp); }
        SHChangeNotify(0x2000,5,file,IntPtr.Zero);
        return file;
    }

    internal static string Inspect(dynamic shell,string link,string launcher,string icon,int port,
        bool repair,bool migrate,string backup) {
        dynamic s=shell.CreateShortcut(link);
        string target=s.TargetPath;
        bool owned=Same(target,launcher);
        bool stale=Stale(target,(string)s.Arguments);
        if(!owned && !(migrate && stale)) return stale ? "stale" : "other";
        if(owned && Same((string)s.IconLocation,icon+",0") && File.Exists(icon)) return "proxy";
        if(!repair) return owned ? "proxy-icon-stale" : "stale";
        Directory.CreateDirectory(backup);
        string copy=Path.Combine(backup,Path.GetFileName(link));
        if(!File.Exists(copy)) File.Copy(link,copy);
        if(!owned) {
            s.TargetPath=launcher;
            s.WorkingDirectory=Path.GetDirectoryName(launcher);
            s.Arguments="--port="+port;
        }
        s.IconLocation=icon+",0";
        s.Save();
        dynamic verified=shell.CreateShortcut(link);
        if(!Same((string)verified.TargetPath,launcher) || !Same((string)verified.IconLocation,icon+",0"))
            throw new IOException("Shortcut verification failed: "+link);
        SHChangeNotify(0x2000,5,link,IntPtr.Zero);
        return "repaired";
    }

    internal static bool Run(string app,int port,bool repair) {
        string icon=repair ? Cache(app,Data) : Path.Combine(Data,"ChatGPT.ico");
        string[] folders={
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.Programs),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar")
        };
        string[] labels={"Desktop","Start","Taskbar"};
        object shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        bool ok=true;
        for(int i=0;i<folders.Length;i++) {
            bool found=false;
            if(Directory.Exists(folders[i])) {
                foreach(string link in Directory.GetFiles(folders[i],"ChatGPT*.lnk")) {
                    try {
                        string state=Inspect(shell,link,Launcher,icon,port,repair,Same(Launcher,Installed),
                            Path.Combine(Data,"Backups",labels[i]));
                        Console.WriteLine(labels[i]+" "+Path.GetFileName(link)+" = "+state);
                        if(state=="stale" || state=="proxy-icon-stale" || (i==2 && state=="other")) ok=false;
                        found=true;
                    } catch(Exception e) { Console.Error.WriteLine(e.Message); ok=false; }
                }
            }
            if(i==2 && !found) Console.WriteLine("Taskbar = unknown (no ChatGPT .lnk)");
        }
        return ok;
    }
}
