using System; using System.IO; using System.Text; using System.Linq; using System.Diagnostics; using System.Threading.Tasks; using System.Runtime.ExceptionServices;
using System.Threading;
internal sealed class AdbDevice {
    static string T(string ru,string en){return Language.Text(ru,en);}
    public CancellationToken Token {get;set;}
    public string Address { get { return serial; } }

    internal static string ParseAddress(string input)
    {
        var text = input.Trim();
        Uri uri;
        if (text.Length != 0 && text.All(character => char.IsLetterOrDigit(character) || ".-:[]".Contains(character))
            && Uri.TryCreate("http://" + text, UriKind.Absolute, out uri) && uri.Host.Length > 0)
        {
            if (!text.Contains(":") || (uri.HostNameType == UriHostNameType.IPv6 && text.EndsWith("]")))
                return text + ":5555";
            int port;
            if (int.TryParse(text.Substring(text.LastIndexOf(':') + 1), out port) && port > 0 && port <= 65535)
                return text;
        }
        throw new InvalidOperationException(T("Введи адрес ТВ, например 192.0.2.1 или 192.0.2.1:5555.","Enter a TV address such as 192.0.2.1 or 192.0.2.1:5555."));
    }

    internal static string ShellQuote(string value) { return "'" + value.Replace("'", "'\"'\"'") + "'"; }


        private readonly string executable;
        private readonly string serial;


        public AdbDevice(string executable, string serial)
        {
            this.executable = executable;
            this.serial = serial;

        }

        public Task<Result> ForDevice(params string[] args)
        {
            return Run(new[] { "-s", serial }.Concat(args).ToArray());
        }

        public async Task Shell(string command)
        {
            (await ForDevice("shell", command)).EnsureSuccess();
        }

        public async Task<bool> Scan(string path)
        {
            string shared = path.StartsWith("/sdcard/", StringComparison.Ordinal)
                ? "/storage/emulated/0/" + path.Substring("/sdcard/".Length) : path;
            string uri = "file://" + string.Join("/", shared.Split('/').Select(Uri.EscapeDataString));
            var result = await ForDevice("shell", "am broadcast -a android.intent.action.MEDIA_SCANNER_SCAN_FILE -d " + ShellQuote(uri));
            return result.Code == 0 && result.Output.Contains("Broadcast completed");
        }

        public Task<Result> Run(params string[] args)
        {
            return Execute(Token,args);
        }

        public Task<Result> Execute(CancellationToken token, params string[] args)
        {
            return Task.Run(() =>
            {
                using (var process = new Process())
                {
                    process.StartInfo = new ProcessStartInfo(executable, string.Join(" ", args.Select(WindowsQuote)))
                    {
                        CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
                        StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
                    };

                    token.ThrowIfCancellationRequested();
                    process.Start();
                    var stdout = process.StandardOutput.ReadToEndAsync();
                    var stderr = process.StandardError.ReadToEndAsync();
                    bool data = args.Contains("push") || args.Contains("pull") ||
                        args.Any(x=>x.StartsWith("sha256sum "));
                    int limit = data ? -1 : args.Contains("install") || args.Any(x=>x.StartsWith("cp -")) ? 3600000 : 30000;
                    using(token.Register(delegate {
                        try { if(!process.HasExited)process.Kill(); }
                        catch(InvalidOperationException){} catch(System.ComponentModel.Win32Exception){}
                    })){
                        if(!process.WaitForExit(limit)){
                            process.Kill();
                            throw new TimeoutException(T("ТВ не отвечает.","TV timed out."));
                        }
                    }
                    token.ThrowIfCancellationRequested();
                    return new Result(process.ExitCode, stdout.GetAwaiter().GetResult() + (process.ExitCode == 0 ? "" : stderr.GetAwaiter().GetResult()));
                }
            });
        }

    internal static string WindowsQuote(string value)
    {
        var quoted = new StringBuilder("\"");
        int slashes = 0;
        foreach (char character in value)
        {
            if (character == '\\') { slashes++; continue; }
            quoted.Append('\\', character == '"' ? slashes * 2 + 1 : slashes).Append(character);
            slashes = 0;
        }
        return quoted.Append('\\', slashes * 2).Append('"').ToString();
    }

}
internal sealed class Result
    {
        public readonly int Code;
        public readonly string Output;
        public Result(int code, string output) { Code = code; Output = output; }
        public void EnsureSuccess()
        {
            if (Code != 0) throw new InvalidOperationException(Output.Trim().Length == 0 ? Language.Text("ADB завершился с ошибкой.","ADB failed.") : Output.Trim());
        }
    }
