using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Text.RegularExpressions;

[assembly: System.Reflection.AssemblyProduct("TVPushr")]
[assembly: System.Reflection.AssemblyTitle("TVPushr")]
[assembly: System.Reflection.AssemblyVersion("0.5.1.0")]
internal sealed partial class Explorer : IWin32Window
{
    const string Home = "/sdcard";
    const string Guide = @"1. Подключите ТВ и компьютер к одной доверенной домашней сети.
2. На ТВ откройте Настройки → Система → Об устройстве. Нажмите 7 раз на «Сборка Android TV». Названия меню могут отличаться.
3. В разделе «Для разработчиков» включите отладку по сети (ADB). На некоторых ТВ её включает «Отладка по USB».
4. Посмотрите IP в настройках сети ТВ. Введите его здесь, при необходимости добавьте :порт. По умолчанию используется 5555.
5. Нажмите «Подключить» и разрешите доступ на ТВ для своего ПК. При необходимости повторите подключение.

Если ТВ требует код сопряжения, сначала выполните adb pair IP:порт_сопряжения в терминале из папки Platform-Tools. Здесь укажите порт подключения из меню беспроводной отладки.

После работы отключите отладку на ТВ. Не открывайте порт на роутере.";
    static readonly bool portable=File.Exists(Path.Combine(Application.StartupPath,"portable.flag"));
    readonly string prefs = Path.Combine(portable?Path.Combine(Application.StartupPath,"settings"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TVFiles"),"connection.txt");
    string exe, folder=Home;
    AdbDevice device;
    bool busy;

    [STAThread] static void Main(){
        Application.EnableVisualStyles();
        WindowsFormsSynchronizationContext.AutoInstall=false;
        do{restart=false;var client=new Explorer(null);client.window.ShowDialog();}while(restart);
    }
    internal Explorer(bool? testEnglish){
        if(testEnglish.HasValue){english=testEnglish.Value;dark=!english;}else ReadOptions();
        if(testEnglish.HasValue)prefs=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".txt");
        BuildShell();
        exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Android","Sdk","platform-tools","adb.exe");
        try {
            var saved=testEnglish.HasValue?new[]{"",""}:File.ReadAllLines(prefs);
            if(saved.Length==0)saved=new[]{""};
            ip.Text=saved[0];
            if(saved.Length>1 && File.Exists(saved[1])) exe=saved[1];
        } catch(IOException){} catch(UnauthorizedAccessException){}

        space.Text=T("Нет подключения","Not connected");
        location.Text=T("Общее хранилище","Shared storage");
        FindTools();

        ApplyTheme();
        status.Text=File.Exists(exe)?T("Введите IP и подтвердите доступ на ТВ.","Enter the IP and approve access on your TV."):T("Для начала выберите adb.exe из Android SDK Platform-Tools.","Choose adb.exe from Android SDK Platform-Tools to start.");
    }
    async void Run(Func<Task> fn)
    {
        if(busy)return;
        busy=true;UpdateActions();
        try { await fn(); }
        catch(OperationCanceledException){status.Text=T("Отменено","Cancelled");}
        catch(Exception ex){
            status.Text=T("Ошибка • ","Error • ")+ex.Message;
            MessageBox.Show(this,ex.Message,"TVPushr",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        } finally {
            busy=false;UpdateActions();if(closePending)window.Close();
        }
    }
    const string EnglishGuide=@"1. Connect the TV and PC to a trusted home network.
2. On the TV open Settings → System → About. Press Android TV build seven times.
3. Enable network debugging in Developer options. Some models use USB debugging instead.
4. Choose Find TV or enter the TV IP and optional port (default 5555).
5. Click Connect and approve your PC on the TV.

If a pairing code is required, run adb pair IP:pairing_port in Platform-Tools first. Use the separate connection port here.

Turn debugging off after use. Do not forward ADB ports on your router.";
    static bool restart;
    static bool english {get{return Language.English;}set{Language.English=value;}}
    bool dark=true, moving;
    string clipboard;
    internal static string T(string ru,string en){return Language.Text(ru,en);}
    string Options {get{return Path.ChangeExtension(prefs,"ui");}}
    string preferred;
    void ReadOptions(){
        english=true;
        try{
            var data=File.ReadAllLines(Options);
            if(data.Length>=1 && data[0]=="ru")english=false;
            if(data.Length>=2)dark=data[1]=="dark";
            if(data.Length>2)preferred=data[2];
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void SaveOptions(){
        Directory.CreateDirectory(Path.GetDirectoryName(prefs));
        File.WriteAllLines(Options,new[]{english?"en":"ru",dark?"dark":"light",exe});
    }
    static string ShellQuote(string value){return AdbDevice.ShellQuote(value);}
}
