using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class AppLocator {
    const string Family = "OpenAI.Codex_2p2nqsd0c76g0";
    static readonly string[] Names = { "ChatGPT.exe", "Codex.exe" };
    static readonly string Saved = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ChatGPT-Proxy", "selected-path.txt");

    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
    static extern int GetPackagesByPackageFamily(string family, ref uint count, [Out] IntPtr[] names, ref uint length, IntPtr buffer);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
    static extern int GetPackagePathByFullName(string name, ref uint length, StringBuilder path);

    static string StoreApp() {
        uint count=0, length=0;
        if (GetPackagesByPackageFamily(Family,ref count,null,ref length,IntPtr.Zero)!=122 || count==0)
            return null;
        IntPtr[] names=new IntPtr[count];
        IntPtr buffer=Marshal.AllocHGlobal(checked((int)length*2));
        try {
            if(GetPackagesByPackageFamily(Family,ref count,names,ref length,buffer)!=0)
                throw new Exception("应用可能正在更新，请稍后重试。");
            string best=null;
            Version latest=new Version(0,0);
            foreach (IntPtr ptr in names) {
                if (ptr==IntPtr.Zero) continue;
                string full=Marshal.PtrToStringUni(ptr);
                string[] fields=full.Split('_');
                Version version;
                if (fields.Length<2 || !Version.TryParse(fields[1],out version) || version<=latest) continue;
                uint size=32768;
                var path=new StringBuilder((int)size);
                if(GetPackagePathByFullName(full,ref size,path)!=0) continue;
                string found=InFolder(path.ToString());
                if (found!=null) { best=found; latest=version; }
            }
            return best;
        } finally { Marshal.FreeHGlobal(buffer); }
    }

    internal static string InFolder(string root) {
        foreach (string dir in new[]{Path.Combine(root,"app"),root})
            foreach (string name in Names) {
                string file=Path.Combine(dir,name);
                if (File.Exists(file)) return file;
            }
        return null;
    }

    // Reject relative paths, UNC paths, and the bundled command-line executable.
    internal static bool Valid(string file) {
        if (String.IsNullOrWhiteSpace(file) || file.Length<4 || file[1]!=':' || file[2]!='\\') return false;
        if (!File.Exists(file)) return false;
        if (String.Equals(Path.GetFileName(file),"ChatGPT.exe",StringComparison.OrdinalIgnoreCase)) return true;
        return String.Equals(Path.GetFileName(file),"Codex.exe",StringComparison.OrdinalIgnoreCase)
            && File.Exists(Path.Combine(Path.GetDirectoryName(file),"resources","app.asar"));
    }

    static IEnumerable<string> Candidates() {
        foreach (string hive in new[]{"HKEY_CURRENT_USER","HKEY_LOCAL_MACHINE"})
            foreach (string name in Names) {
                string key=hive+@"\Software\Microsoft\Windows\CurrentVersion\App Paths\"+name;
                string file=Registry.GetValue(key,"",null) as string;
                if (file!=null) yield return file.Trim('"');
            }
        foreach (string root in new[]{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs"),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)}) {
            if (String.IsNullOrEmpty(root)) continue;
            foreach (string dir in new[]{"ChatGPT","Codex",@"OpenAI\ChatGPT",@"OpenAI\Codex"})
                yield return InFolder(Path.Combine(root,dir));
        }
    }

    static string Choose() {
        using (var dialog=new OpenFileDialog()) {
            dialog.Title="选择可信的 ChatGPT 或 Codex 桌面应用";
            dialog.Filter="ChatGPT / Codex|ChatGPT.exe;Codex.exe";
            dialog.RestoreDirectory=true;
            if (dialog.ShowDialog()!=DialogResult.OK) return null;
            if (!Valid(dialog.FileName)) throw new Exception("请选择 ChatGPT.exe 或带有 resources\\app.asar 的 Codex 桌面程序。");
            return Remember(dialog.FileName);
        }
    }

    static string Remember(string file) {
        Directory.CreateDirectory(Path.GetDirectoryName(Saved));
        File.WriteAllText(Saved,file);
        return file;
    }

    internal static string Resolve(bool interactive, bool choose) {
        if (choose) return Choose();
        if (File.Exists(Saved)) {
            string saved=File.ReadAllText(Saved).Trim();
            if (Valid(saved)) return saved;
        }
        string store=StoreApp();
        if (store!=null) return store;
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string file in Candidates()) {
            if (!Valid(file) || !seen.Add(file)) continue;
            if (!interactive) { Console.WriteLine("Candidate: "+file); continue; }
            var answer=MessageBox.Show("找到桌面程序，请确认来源可信后再启动并记住路径。\n\n"+file,
                "ChatGPT Proxy",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2);
            if (answer==DialogResult.Yes) return Remember(file);
            if (answer==DialogResult.Cancel) return null;
        }
        if (interactive) return Choose();
        throw new Exception("未找到已确认的桌面应用。请运行 --select 选择程序。");
    }
}
