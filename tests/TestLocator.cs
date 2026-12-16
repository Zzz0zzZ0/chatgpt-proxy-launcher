using System;
using System.IO;
class TestLocator {
    static void Expect(bool condition) {
        if (!condition) throw new Exception("Unexpected locator result");
    }
    static void Main() {
        string root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString())).FullName;
        try {
            Expect(AppLocator.InFolder(root)==null);
            Expect(!AppLocator.Valid("ChatGPT.exe"));
            string cli=Path.Combine(root,"codex.exe");
            File.WriteAllText(cli,"");
            Expect(!AppLocator.Valid(cli));
            string resources=Directory.CreateDirectory(Path.Combine(root,"resources")).FullName;
            File.WriteAllText(Path.Combine(resources,"app.asar"),"");
            Expect(AppLocator.Valid(cli));
            string app=Path.Combine(Directory.CreateDirectory(Path.Combine(root,"app")).FullName,"ChatGPT.exe");
            File.WriteAllText(app,"");
            Expect(AppLocator.InFolder(root)==app && AppLocator.Valid(app));
            File.Delete(app);
            Expect(!AppLocator.Valid(app));
            Console.WriteLine("Locator tests passed.");
        } finally { Directory.Delete(root,true); }
    }
}
