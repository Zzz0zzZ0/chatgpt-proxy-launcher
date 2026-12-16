using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

internal static class ChatProxy {
    const string Family = "OpenAI.Codex_2p2nqsd0c76g0";
    const int DefaultPort = 7890;
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
    static extern int GetPackagesByPackageFamily(string family, ref uint count, [Out] IntPtr[] names, ref uint length, IntPtr buffer);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
    static extern int GetPackagePathByFullName(string name, ref uint length, StringBuilder path);

    static string ResolveApp() {
        uint count=0, length=0;
        if (GetPackagesByPackageFamily(Family,ref count,null,ref length,IntPtr.Zero)!=122 || count==0)
            throw new Exception("没有找到已安装的 ChatGPT。");
        IntPtr[] names=new IntPtr[count];
        IntPtr buffer=Marshal.AllocHGlobal(checked((int)length*2));
        try {
            if(GetPackagesByPackageFamily(Family,ref count,names,ref length,buffer)!=0)
                throw new Exception("应用可能正在更新，请稍后重试。");
            for(int i=0;i<count;i++){
                uint size=32768;
                var path=new StringBuilder((int)size);
                if(GetPackagePathByFullName(Marshal.PtrToStringUni(names[i]),ref size,path)!=0) continue;
                string exe=Path.Combine(path.ToString(),"app","ChatGPT.exe");
                if(File.Exists(exe)) return exe;
            }
        } finally { Marshal.FreeHGlobal(buffer); }
        throw new Exception("当前 ChatGPT 安装包中未找到应用程序。");
    }
    [STAThread]
    static int Main(string[] args) {
        bool check=Array.IndexOf(args,"--check") >= 0;
        int port=DefaultPort;
        try {
            bool specified=false;
            foreach (string arg in args) {
                if (arg=="--check") continue;
                if (specified || !arg.StartsWith("--port=",StringComparison.Ordinal) ||
                    !Int32.TryParse(arg.Substring(7),System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture,out port) || port<1 || port>65535)
                    throw new ArgumentException("用法 ChatGPT-Proxy.exe [--port=7890] [--check]，端口范围 1–65535。");
                specified=true;
            }
            string proxy="http://127.0.0.1:"+port;
            string exe=ResolveApp();
            var info=new ProcessStartInfo(exe,"--proxy-server="+proxy);
            info.WorkingDirectory=Path.GetDirectoryName(exe);
            info.UseShellExecute=false;
            foreach(string key in new[]{"HTTP_PROXY","HTTPS_PROXY","ALL_PROXY"})
                info.EnvironmentVariables[key]=proxy;
            info.EnvironmentVariables["NO_PROXY"]="localhost,127.0.0.1,::1,[::1],.localhost";
            info.EnvironmentVariables["NODE_USE_ENV_PROXY"]="1";
            using(var socket=new TcpClient()) {
                var ar=socket.BeginConnect("127.0.0.1",port,null,null);
                if(!ar.AsyncWaitHandle.WaitOne(2000)) throw new Exception("代理连接超时，请检查本机代理。");
                socket.EndConnect(ar);
            }
            if(check) {
                Console.WriteLine("OK  "+proxy+"  NODE_USE_ENV_PROXY="+info.EnvironmentVariables["NODE_USE_ENV_PROXY"]);
                return 0;
            }
            using(Process app=Process.Start(info)) {}
            return 0;
        } catch(Exception e) {
            string message=e is SocketException ? "无法连接到本机代理 127.0.0.1:"+port+"，请确认代理已启动。" : e.Message;
            if(check) Console.Error.WriteLine(message);
            else MessageBox.Show(message,"ChatGPT 代理启动",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return 1;
        }
    }
}
