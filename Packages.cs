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
    async Task Install(){
        using(var d=new OpenFileDialog{Filter="Android APK|*.apk"}){
            if(d.ShowDialog()!=DialogResult.OK || !Confirm(T("Установить или обновить приложение на ТВ? Используйте только доверенные APK.\n","Install or update on TV? Use trusted APKs only.\n")+d.FileName))return;
            status.Text=T("Установка…","Installing…");
            await PackageResult(device.ForDevice("install","-r",d.FileName));
        }
    }
    async Task PackageResult(Task<Result> request){
        var result=await request;result.EnsureSuccess();
        if(!result.Output.Split('\n').Any(x=>x.Trim()=="Success"))throw new IOException(result.Output);
        status.Text=T("Готово","Done");
    }
    static string[] Packages(string output){
        return output.Split('\n').Select(x=>x.Trim()).Where(x=>Regex.IsMatch(x,@"^package:[A-Za-z0-9_]+(\.[A-Za-z0-9_]+)+$"))
            .Select(x=>x.Substring(8)).Distinct().OrderBy(x=>x).ToArray();
    }
    async Task Apps(){
        var packages=Packages(await Read("pm list packages -3 --user current"));
        if(packages.Length==0){status.Text=T("Сторонних приложений нет.","No third-party apps.");return;}
        string id=Pick(T("Сторонние приложения","Third-party apps"),packages);
        if(id==null)return;
        using(var dialog=new Form{Text=id,ClientSize=new Size(460,68),Font=Font,StartPosition=FormStartPosition.CenterParent}){
            var launch=new Button{Text=T("Открыть","Launch"),DialogResult=DialogResult.Yes,Left=10,Top=14,Width=135,Height=36};
            var stop=new Button{Text=T("Остановить","Force stop"),DialogResult=DialogResult.No,Left=155,Top=14,Width=145,Height=36};
            var remove=new Button{Text=T("Удалить","Uninstall"),DialogResult=DialogResult.Retry,Left=310,Top=14,Width=135,Height=36,ForeColor=Color.Firebrick};
            dialog.Controls.AddRange(new Control[]{launch,stop,remove});
            switch(dialog.ShowDialog(this)){
                case DialogResult.Yes:
                    await device.Shell("monkey -p "+id+" -c android.intent.category.LEANBACK_LAUNCHER -c android.intent.category.LAUNCHER 1");
                    status.Text=T("Запрос запуска отправлен • ","Launch requested • ")+id;break;
                case DialogResult.No:
                    if(Confirm(T("Принудительно остановить? Несохранённые данные могут потеряться.\n","Force stop? Unsaved data may be lost.\n")+id)){
                        await device.Shell("am force-stop --user current "+id);
                        status.Text=T("Остановлено • ","Stopped • ")+id;
                    }break;
                case DialogResult.Retry:
                    if(Confirm(T("Удалить приложение и его данные для текущего пользователя?\n","Uninstall app and delete its data for the current user?\n")+id))
                        await PackageResult(device.ForDevice("shell","pm uninstall --user current "+id));
                    break;
            }
        }
    }
}
