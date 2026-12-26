using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Diagnostics;

internal sealed partial class Explorer
{
    async Task Connect()
    {
        string address=AdbDevice.ParseAddress(ip.Text);
        if(device!=null){
            (await device.Run("disconnect",address)).EnsureSuccess();
            model.Text=T("Нет подключения","Not connected"); android.Text="Android TV"; device=null; folder=Home; clipboard=null; files.Items.Clear(); meter.Value=transfer.Value=0;
            space.Text=T("Нет подключения","Not connected");location.Text=T("Общее хранилище","Shared storage");status.Text=T("Отключено","Disconnected");
            return;
        }
        if(!File.Exists(exe))throw new IOException(T("Сначала выберите adb.exe из Platform-Tools.","Select adb.exe from Platform-Tools first."));
        status.Text=T("Подтвердите доступ на экране ТВ…","Approve access on your TV…");
        var candidate=new AdbDevice(exe,address);
        var reply=await candidate.Run("connect",address);
        for(int i=0;i<15;i++){
            var state=await candidate.ForDevice("get-state");
            if(state.Code==0 && state.Output.Trim()=="device"){
                device=candidate;
                Exception failure=null;
                try {
                    await Identify();
                    await LoadDir(Home);
                try {Directory.CreateDirectory(Path.GetDirectoryName(prefs)); File.WriteAllLines(prefs,new[]{address,exe});}
                catch(IOException){} catch(UnauthorizedAccessException){}
                } catch(Exception e){failure=e;}
                if(failure!=null){
                    device=null;folder=Home;files.Items.Clear();android.Text="Android TV";
                    try{await candidate.Run("disconnect",address);}catch(Exception){}
                    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
                }
                return;
            }
            if(!state.Output.Contains("unauthorized") && !state.Output.Contains("offline")) break;
            await Task.Delay(1000);
        }
        throw new IOException(T("Проверьте адрес, отладку и разрешение на ТВ.\n","Check the address, debugging and authorization on the TV.\n")+reply.Output);
    }
    void FindTools(){
        string sdk=Environment.GetEnvironmentVariable("ANDROID_HOME");
        var paths=new[]{preferred,Path.Combine(Application.StartupPath,"platform-tools","adb.exe"),exe,
            sdk==null?null:Path.Combine(sdk,"platform-tools","adb.exe")};
        exe=paths.FirstOrDefault(File.Exists)??"";
    }
    static string[] Addresses(string output){
        return output.Split('\n').Where(x=>x.Contains("_adb-tls-connect._tcp") || x.Contains("_adb._tcp"))
            .Select(x=>x.Trim().Split((char[])null,StringSplitOptions.RemoveEmptyEntries).Last())
            .Where(x=>Regex.IsMatch(x,@"^(\d{1,3}\.){3}\d{1,3}:\d{1,5}$")).Distinct().ToArray();
    }
    async Task Discover(){
        if(!File.Exists(exe))throw new IOException(T("Выберите adb.exe.","Select adb.exe."));
        status.Text=T("Поиск устройств ADB…","Looking for ADB devices…");
        var client=new AdbDevice(exe,"");
        (await client.Run("start-server")).EnsureSuccess();
        await Task.Delay(2200);
        var r=await client.Run("mdns","services");r.EnsureSuccess();
        var addresses=Addresses(r.Output);
        status.Text=T("Найдено устройств ADB: ","ADB devices found: ")+addresses.Length;
        if(addresses.Length==0){status.Text+=T("  •  Укажите IP вручную.","  •  Enter the IP manually.");return;}
        string choice=Pick(T("Устройства ADB • проверьте IP телевизора","ADB devices • verify the TV address"),addresses);
        if(choice!=null)ip.Text=choice;
    }
    string Pick(string title,string[] values){
        using(var dialog=new Form{Text=title,ClientSize=new Size(550,420),StartPosition=FormStartPosition.CenterParent,BackColor=BackColor,ForeColor=ForeColor,Font=Font}){
            var list=new ListBox{Dock=DockStyle.Fill,BackColor=Surface,ForeColor=ForeColor,HorizontalScrollbar=true};
            list.Items.AddRange(values);
            var ok=new Button{Dock=DockStyle.Bottom,Height=40,Text=T("Выбрать","Select"),DialogResult=DialogResult.OK,FlatStyle=FlatStyle.Flat};
            list.DoubleClick+=delegate {ok.PerformClick();};
            dialog.Controls.Add(list);dialog.Controls.Add(ok);dialog.AcceptButton=ok;
            return dialog.ShowDialog(this)==DialogResult.OK?(string)list.SelectedItem:null;
        }
    }
}
