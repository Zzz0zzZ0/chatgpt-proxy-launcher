using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Windows.Forms;

internal static class ChatProxy {
    const int DefaultPort = 7890;
    [STAThread]
    static int Main(string[] args) {
        bool check=Array.IndexOf(args,"--check") >= 0;
        bool locate=Array.IndexOf(args,"--locate") >= 0;
        bool select=Array.IndexOf(args,"--select") >= 0;
        bool repair=Array.IndexOf(args,"--repair") >= 0;
        bool audit=Array.IndexOf(args,"--shortcuts") >= 0;
        bool diagnostic=check || locate || audit || repair;
        int port=DefaultPort;
        try {
            bool specified=false;
            foreach (string arg in args) {
                if (arg=="--shortcuts" || arg=="--repair" || arg=="--check" || arg=="--locate" || arg=="--select") continue;
                if (specified || !arg.StartsWith("--port=",StringComparison.Ordinal) ||
                    !Int32.TryParse(arg.Substring(7),System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture,out port) || port<1 || port>65535)
                    throw new ArgumentException("用法 ChatGPT-Proxy.exe [--port=7890] [--check]，端口范围 1–65535。");
                specified=true;
            }
            string proxy="http://127.0.0.1:"+port;
            if ((select || locate) && args.Length!=1) throw new ArgumentException("--select 和 --locate 需要单独使用。");
            if ((audit && repair) || (check && (audit || repair))) throw new ArgumentException("请选择一个诊断模式。");
            string exe=AppLocator.Resolve(!diagnostic,select);
            if (exe==null) return 2;
            if (locate || select) { Console.WriteLine(exe); return 0; }
            if (audit || repair) return Shortcuts.Run(exe,port,repair) ? 0 : 3;
            if (!check) {
                try { Shortcuts.Run(exe,port,true); }
                catch (Exception warning) { Console.Error.WriteLine(warning.Message); }
            }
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
            if(diagnostic) Console.Error.WriteLine(message);
            else MessageBox.Show(message,"ChatGPT 代理启动",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return 1;
        }
    }
}
