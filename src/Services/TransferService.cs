using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

// Only the final publish step touches the requested destination.
internal sealed class TransferService
{
    readonly AdbDevice adb;
    readonly Action<string> progress;
    public TransferService(AdbDevice device, Action<string> report){
        adb=device;
        progress=report;
    }
    static string Q(string value){return AdbDevice.ShellQuote(value);}
    static string T(string ru,string en){return Language.Text(ru,en);}
    async Task<string> Read(string command){
        var result=await adb.ForDevice("shell",command);
        result.EnsureSuccess();
        return result.Output.Trim();
    }
    internal static long Available(string output){
        var match=Regex.Match(output,@"(?m)^\S+\s+\d+\s+\d+\s+(\d+)\s+\d+%");
        if(!match.Success)throw new IOException(T("Не удалось определить свободное место.","Cannot determine free space."));
        return checked(long.Parse(match.Groups[1].Value)*1024);
    }
    static void CheckSpace(long available,long required){
        if(available<required)throw new IOException(T("Недостаточно места. Нужно байт: ","Insufficient space. Bytes needed: ")+required);
    }
    async Task Verify(string local,string remote){
        progress(T("Проверяю SHA-256","Checking SHA-256"));
        var token=adb.Token;
        string digest=await Task.Run(()=>{
            using(var file=File.OpenRead(local))
            using(var hash=SHA256.Create()){
                byte[] buffer=new byte[1024*1024];
                int n;
                while((n=file.Read(buffer,0,buffer.Length))>0){
                    token.ThrowIfCancellationRequested();
                    hash.TransformBlock(buffer,0,n,buffer,0);
                }
                hash.TransformFinalBlock(buffer,0,0);
                return BitConverter.ToString(hash.Hash).Replace("-","");
            }
        },token);
        var actual=await Read("sha256sum < "+Q(remote));
        if(!String.Equals(actual.Split((char[])null,StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(),digest,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(T("SHA-256 не совпадает.","SHA-256 mismatch."));
        token.ThrowIfCancellationRequested();
    }
    public async Task<bool> Upload(string local,string remote,Func<string,bool> replace){
        string q=Q(remote);
        string kind=await Read("if [ -L "+q+" ] || [ -d "+q+" ]; then echo blocked; elif [ -e "+q+" ]; then echo exists; else echo new; fi");
        if(kind=="exists" && !replace(remote))return false;
        if(kind!="exists" && kind!="new")throw new IOException(T("Путь занят или недоступен.","Destination unavailable."));
        long length=new FileInfo(local).Length;
        CheckSpace(Available(await Read("df -k /sdcard/")),length);
        string temp=remote.Substring(0,remote.LastIndexOf('/')+1)+".tvpushr-"+Guid.NewGuid().ToString("N");
        Exception failure;
        try{
            await Copy(true,local,temp,length);
            await Verify(local,temp);
            string publish="mv "+(kind=="exists"?"-fT":"-nT")+" -- "+Q(temp)+" "+q+" && test ! -e "+Q(temp);
            (await adb.Execute(CancellationToken.None,"-s",adb.Address,"shell",publish)).EnsureSuccess();
            return true;
        }catch(Exception e){failure=e;}
        {
            try{(await adb.Execute(CancellationToken.None,"-s",adb.Address,"shell","rm -f -- "+Q(temp))).EnsureSuccess();}
            catch(Exception){progress(T("Проверьте временный файл ","Check temporary file ")+temp);}
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
            return false;
        }
    }
    public async Task Download(string remote,string local,bool overwrite){
        long length=long.Parse(await Read("stat -c %s "+Q(remote)));
        string root=Path.GetPathRoot(local);
        if(!root.StartsWith(@"\\"))
            CheckSpace(new DriveInfo(root).AvailableFreeSpace,length);
        string temp=Path.Combine(Path.GetDirectoryName(local),Guid.NewGuid()+".part");
        try{
            await Copy(false,temp,remote,length);
            await Verify(temp,remote);
            if(overwrite && File.Exists(local))File.Replace(temp,local,null);
            else File.Move(temp,local);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    async Task Copy(bool upload,string local,string remote,long length){
        var timer=System.Diagnostics.Stopwatch.StartNew();
        var job=upload?adb.ForDevice("push","-z","none",local,remote):adb.ForDevice("pull",remote,local);
        while(await Task.WhenAny(job,Task.Delay(900))!=job){
            long bytes=0;
            try{
                if(upload){
                    var probe=adb.ForDevice("shell","stat -c %s "+Q(remote));
                    if(await Task.WhenAny(job,probe)==job)break;
                    long.TryParse((await probe).Output.Trim(),out bytes);
                }else if(File.Exists(local))bytes=new FileInfo(local).Length;
            }catch(Exception){continue;}
            if(bytes<=0 || length<=0)continue;
            double rate=bytes/timer.Elapsed.TotalSeconds;
            var eta=TimeSpan.FromSeconds(Math.Min(864000,Math.Max(0,(length-bytes)/rate)));
            Report(Math.Min(999,1000.0*bytes/length),String.Format("{0:0.0}%   •   {1:0.00} MiB/s   •   ~{2:00}:{3:00}",100.0*bytes/length,rate/1048576,(int)eta.TotalMinutes,eta.Seconds));
        }
        (await job).EnsureSuccess();
    }
    public Action<double,string> Report=delegate{};
}
