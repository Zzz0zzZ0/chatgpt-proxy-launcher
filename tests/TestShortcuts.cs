using System;
using System.IO;
using System.Drawing;
using System.Linq;

class TestShortcuts {
    static void Assert(bool value) {
        if (!value) throw new Exception("Shortcut test failed");
    }
    [STAThread]
    static void Main() {
        string root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString())).FullName;
        try {
            string app=Path.Combine(root,"ChatGPT.exe");
            string source=Path.Combine(Directory.CreateDirectory(Path.Combine(root,"resources")).FullName,"chatgpt-app-light.ico");
            using(var stream=File.Create(source)) SystemIcons.Information.Save(stream);
            string icon=Shortcuts.Cache(app,root);
            Assert(File.ReadAllBytes(icon).SequenceEqual(File.ReadAllBytes(source)));
            DateTime initial=File.GetLastWriteTimeUtc(icon);
            Shortcuts.Cache(app,root);
            Assert(initial==File.GetLastWriteTimeUtc(icon));
            using(var stream=File.Create(source)) SystemIcons.Warning.Save(stream);
            Assert(icon==Shortcuts.Cache(app,root));
            Assert(File.ReadAllBytes(icon).SequenceEqual(File.ReadAllBytes(source)));

            string stale=@"C:\Program Files\WindowsApps\OpenAI.Codex_1.2.3.4_x64__2p2nqsd0c76g0\app\ChatGPT.exe";
            Assert(Shortcuts.Stale(stale,""));
            Assert(!Shortcuts.Stale(stale,"--custom"));
            Assert(!Shortcuts.Stale(app,""));
            string link=Path.Combine(root,"ChatGPT.lnk");
            string backup=Path.Combine(root,"saved");
            string launcher=typeof(TestShortcuts).Assembly.Location;
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic s=shell.CreateShortcut(link);
            s.TargetPath=stale;
            s.Save();
            byte[] original=File.ReadAllBytes(link);
            Assert(Shortcuts.Inspect(shell,link,launcher,icon,1234,false,true,backup)=="stale");
            Assert(original.SequenceEqual(File.ReadAllBytes(link)));
            Assert(Shortcuts.Inspect(shell,link,launcher,icon,1234,true,true,backup)=="repaired");
            Assert(original.SequenceEqual(File.ReadAllBytes(Path.Combine(backup,"ChatGPT.lnk"))));
            byte[] repaired=File.ReadAllBytes(link);
            Assert(Shortcuts.Inspect(shell,link,launcher,icon,7890,true,true,backup)=="proxy");
            Assert(repaired.SequenceEqual(File.ReadAllBytes(link)));
            Assert(shell.CreateShortcut(link).Arguments=="--port=1234");
            Console.WriteLine("Cache, migration, backup, port and idempotence passed.");
        } finally { Directory.Delete(root,true); }
    }
}
