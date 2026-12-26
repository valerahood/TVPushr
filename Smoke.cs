using System;
using System.Threading.Tasks;
using System.Threading;
using System.IO;
using System.Windows.Forms;
using System.Text;
internal sealed partial class Explorer
{
    class Smoke {
        [STAThread] public static int Main(string[] args){
            if(args.Length>0){
                Console.OutputEncoding=new UTF8Encoding(false);
                string cmd=args[args.Length-1];
                if(args[0]=="connect" && Environment.GetEnvironmentVariable("TVPUSHR_FAKE_OFFLINE")=="1"){
                    Guid marker=Guid.Parse(Environment.GetEnvironmentVariable("TVPUSHR_MARKER"));
                    File.WriteAllText(Path.Combine(Path.GetTempPath(),marker.ToString()),"ok");
                }
                if(args[0]=="connect" || args[0]=="disconnect")return 0;
                if(cmd=="get-state" && Environment.GetEnvironmentVariable("TVPUSHR_FAKE_OFFLINE")=="1"){
                    if(!File.Exists(Path.Combine(Path.GetTempPath(),Environment.GetEnvironmentVariable("TVPUSHR_MARKER"))))return 1;
                }
                if(cmd.StartsWith("cd ") && Environment.GetEnvironmentVariable("TVPUSHR_FAKE_LIST_ERROR")=="1")return 1;
                if(cmd=="get-state")Console.WriteLine("device");
                else if(cmd.StartsWith("getprop "))Console.Write("Android TV\n12\n");
                else if(cmd.StartsWith("df ")) Console.WriteLine("/dev/fuse 100000 75000 25000 75% /storage/emulated");
                else if(cmd.StartsWith("cd ")) Console.Write("f:2048:Кино 1.mp4\0d:0:Download\0");
                else if(cmd=="slow")Thread.Sleep(10000);
                else if(cmd.StartsWith("if [ -L "))Console.WriteLine("new");
                else if(cmd.StartsWith("stat -c"))Console.WriteLine("6");
                else if(cmd.StartsWith("sha256sum "))Console.WriteLine("AF2BDBE1AA9B6EC1E2ADE1D694F41FC71A831D0268E9891562113D8A62ADD1BF  -");
                else if(cmd.StartsWith("am broadcast"))Console.WriteLine("Broadcast completed");
                else if(cmd.StartsWith("mv -nT") || cmd.StartsWith("rm -f"))return 0;
                else if(args.Length>3 && args[2]=="push" && cmd.StartsWith("/sdcard/.tvpushr-"))return 0;
                else if(args.Length>3 && args[2]=="pull" && args[3]=="/sdcard/test.txt")System.IO.File.WriteAllText(cmd,"sample");
                else return 1;
                return 0;
            }
            if(AdbDevice.ParseAddress("192.0.2.1")!="192.0.2.1:5555" || Valid("../x") || Valid("..") || ShellQuote("a'b")!="'a'\"'\"'b'")return 2;
            if(Addresses("tv _adb-tls-connect._tcp. 192.0.2.1:1234\npair _adb-tls-pairing._tcp. 192.0.2.1:4444").Length!=1)return 4;
            if(Packages("package:com.example.tv\npackage:com.bad;rm\npackage:com.example.tv").Length!=1)return 5;
            foreach(string dest in new[]{"/sdcard/a/b","/sdcard/../data","/other/a","/sdcard/a"}){
                try {FileCommand("/sdcard/a",dest,false);return 6;}catch(System.IO.IOException){}
            }
            if(!FileCommand("/sdcard/a","/sdcard/b",true).StartsWith("mv -nT"))return 7;
            WindowsFormsSynchronizationContext.AutoInstall=false;
            var fresh=new Explorer(false);
            fresh.ReadOptions();
            if(!english || fresh.window.Icon==null || (File.Exists(Path.Combine(Application.StartupPath,"platform-tools","adb.exe")) && fresh.exe!=Path.Combine(Application.StartupPath,"platform-tools","adb.exe")))return 8;
            try{
                File.WriteAllLines(fresh.Options,new[]{"ru","dark"});
                fresh.ReadOptions();
                if(english)return 9;
            }finally{File.Delete(fresh.Options);fresh.window.Close();}
            int result=3;
            foreach(bool en in new[]{false,true}){
            result=3;
            var app=new Explorer(en);
            var win=app.window;
            win.Opacity=0;win.ShowInTaskbar=false;
            win.ContentRendered+=async delegate {
                try{
                    app.ip.Text="192.0.2.1";
                    Capture(app,"offline",en);
                    app.exe=Application.ExecutablePath;
                    try{await app.Connect();}finally{System.IO.File.Delete(app.prefs);}
                    if(app.android.Text!="Android 12")throw new Exception("Device info failed");

                    string local=System.IO.Path.GetTempFileName();
                    try{
                        (await app.device.ForDevice("pull","/sdcard/test.txt",local)).EnsureSuccess();
                        if(System.IO.File.ReadAllText(local)!="sample")throw new Exception("Pull failed");
                    }finally{System.IO.File.Delete(local);}
                    app.UpdateActions();
                    if(app.files.Items.Count!=2 || ((Entry)app.files.Items[0]).Text!="Download" || ((Entry)app.files.Items[1]).Text!="Кино 1.mp4" || app.meter.Value!=750)throw new Exception("Listing failed");
                    app.files.SelectedIndex=1;
                    await app.Take(false);app.UpdateActions();
                    if(app.clipboard!="/sdcard/Кино 1.mp4" || !app.Btn("paste").IsVisible)throw new Exception("Copy failed");
                    await TestTransfers(app);
                    if(app.transfer.Value!=1000 || app.log.Items.Count!=1)throw new Exception("Transfer failed");
                    app.clipboard=null;app.UpdateActions();
                    app.files.Items.Clear();
                    foreach(var folder in new[]{"Download","Movies","Music","Pictures"})app.files.Items.Add(new Entry(folder,true,"0"));
                    app.files.Items.Add(new Entry("Winter in the city.mp4",false,"734003200"));
                    app.files.Items.Add(new Entry("Tropical Sunset.jpg",false,"2867200"));
                    app.files.Items.Add(new Entry("Coffee break.mp3",false,"8567200"));
                    app.files.SelectedIndex=4;
                    app.status.Text=T("7 объектов   •   Перетащите файлы сюда для отправки.","7 items   •   Drop files here to upload.");
                    app.meter.Value=445;app.space.Text=T("Свободно\n6,53 ГиБ из 11,75 ГиБ","Free space\n6.53 GiB of 11.75 GiB");
                    Capture(app,"online",en);
                    win.Width=win.MinWidth;win.Height=win.MinHeight;win.UpdateLayout();
                    if(app.Btn("more").TranslatePoint(new System.Windows.Point(app.Btn("more").ActualWidth,0),win).X>win.ActualWidth-30)throw new Exception("Overflow");
                    app.dark=!app.dark;app.ApplyTheme();win.UpdateLayout();
                    await app.Connect();app.UpdateActions();
                    if(app.device!=null || app.files.Items.Count!=0)throw new Exception("Disconnect failed");
                    Environment.SetEnvironmentVariable("TVPUSHR_FAKE_LIST_ERROR","1");
                    try{
                        try{await app.Connect();throw new Exception("Expected list failure");}
                        catch(InvalidOperationException){if(app.device!=null)throw new Exception("Stale session");}
                    }finally{Environment.SetEnvironmentVariable("TVPUSHR_FAKE_LIST_ERROR",null);}
                    result=0;
                }catch(Exception e){Console.WriteLine(e);}
                win.Close();
            };
            win.ShowDialog();
            Console.WriteLine((en?"EN":"RU")+" smoke test result: "+result);
            if(result!=0)return result;
            }
            return result;
        }
        static async Task TestTransfers(Explorer app){
            string marker=Guid.NewGuid().ToString();
            Environment.SetEnvironmentVariable("TVPUSHR_MARKER",marker);
            Environment.SetEnvironmentVariable("TVPUSHR_FAKE_OFFLINE","1");
            try{
                if(!await app.Recover())throw new Exception("Recovery failed");
            }finally{
                Environment.SetEnvironmentVariable("TVPUSHR_FAKE_OFFLINE",null);
                Environment.SetEnvironmentVariable("TVPUSHR_MARKER",null);
                File.Delete(Path.Combine(Path.GetTempPath(),marker));
            }
            var queue=new TransferQueue();
            int retries=0;
            await queue.Run(new[]{"bad","retry","ok","skip"},path=>{
                if(path=="bad" || (path=="retry" && retries==1))throw new IOException();
                return Task.FromResult(path!="skip");
            },()=>Task.FromResult(++retries==2),delegate{},CancellationToken.None);
            if(queue.Completed!=2 || queue.Failed!=1 || queue.Skipped!=1 || retries!=2)throw new Exception("Queue");
            if(TransferService.Available("/dev/fuse 100 80 20 80% /")!=20480)throw new Exception("Space");
            using(var stop=new CancellationTokenSource(250)){
                try{await app.device.Execute(stop.Token,"slow");throw new Exception("Cancellation");}
                catch(OperationCanceledException){}
            }
            var service=new TransferService(app.device,delegate{});
            var pathLocal=Path.GetTempFileName();
            try{
                File.WriteAllText(pathLocal,"damaged");
                try{await service.Upload(pathLocal,"/sdcard/test.txt",p=>true);throw new Exception("Corruption accepted");}
                catch(InvalidDataException){}
                await service.Download("/sdcard/test.txt",pathLocal,true);
                if(File.ReadAllText(pathLocal)!="sample")throw new Exception("Download");
                await app.Upload(new[]{pathLocal});
                if(!app.log.Items[0].ToString().StartsWith("✓"))throw new Exception("Upload");
            }finally{File.Delete(pathLocal);}
        }
        static void Capture(Explorer app,string state,bool en){
            if(Environment.GetEnvironmentVariable("TVPUSHR_CAPTURE")!="1")return;
            var root=(System.Windows.FrameworkElement)app.window.Content;
            root.UpdateLayout();
            var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
            bmp.Render(root);
            var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
            png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
            using(var file=System.IO.File.Create("../../work/"+state+(en?"-light":"-dark")+".png"))png.Save(file);
        }
    }
}
