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
    static string SizeText(long n)
    {
        double value=n; int i=0;
        while(value>=1024 && i<4){i++;value/=1024;}
        return value.ToString("0.##")+" "+new[]{T("Б","B"),T("КиБ","KiB"),T("МиБ","MiB"),T("ГиБ","GiB"),T("ТиБ","TiB")}[i];
    }
    async Task<string> Read(string cmd)
    {
        var r=await device.ForDevice("shell",cmd);
        r.EnsureSuccess();
        if(r.Output.Contains('\uFFFD'))throw new IOException(T("Не удалось прочитать имя файла в UTF-8.","Could not decode a file name as UTF-8."));
        return r.Output;
    }
    async Task LoadDir(string path)
    {
        status.Text=T("Читаю папку…","Reading folder…");
        string raw=await Read("cd "+ShellQuote(path)+" && ls -a . >/dev/null || exit 1; "+
            "for f in ./* ./.[!.]* ./..?*; do [ -L \"$f\" ] && continue; "+
            "if [ -d \"$f\" ]; then t=d; n=0; elif [ -f \"$f\" ]; then t=f; n=$(stat -c %s \"$f\") || exit 1; else continue; fi; "+
            "printf '%s:%s:%s\\000' \"$t\" \"$n\" \"${f#./}\"; done; exit 0");
        var entries=raw.Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries).OrderBy(x=>x[0]).ThenBy(x=>x.Substring(x.IndexOf(':',2)+1),StringComparer.CurrentCultureIgnoreCase);
        files.Items.Clear();
        folder=path;location.Text=folder.Replace("/","   ›   ").TrimStart(' ','›');

            foreach(var entry in entries){
                var parts=entry.Split(new[]{':'},3);
                if(parts.Length!=3 || !Valid(parts[2]))continue;
                bool dir=parts[0]=="d";
                var item=new Entry(parts[2],dir,parts[1]);
                files.Items.Add(item);
            }

        status.Text=files.Items.Count+T(" объектов   •   Двойной щелчок открывает папку или скачивает файл. Перетащите файлы сюда для отправки."," items   •   Double-click to open or download. Drop files here to upload.");
        meter.Value=0;space.Text=T("Свободное место неизвестно","Free space unknown");
        var df=await device.ForDevice("shell","df -k /sdcard/");
        var match=Regex.Match(df.Output,@"(?m)^\S+\s+(\d+)\s+\d+\s+(\d+)\s+\d+%");
        if(df.Code==0 && match.Success){
            long total=long.Parse(match.Groups[1].Value)*1024,free=long.Parse(match.Groups[2].Value)*1024;
            if(total>0 && free<=total){
                meter.Value=(int)(1000.0*(total-free)/total);
                space.Text=T("Свободно\n","Free space\n")+SizeText(free)+T(" из "," of ")+SizeText(total);
            }
        }
    }
    static bool Valid(string name){
        return !string.IsNullOrWhiteSpace(name) && name!="." && name!=".." && !name.Any(char.IsControl) && !name.Contains("/") && !name.Contains("\\");
    }
    Entry Selected(){
        if(files.SelectedItems.Count==0)throw new IOException(T("Выберите файл или папку.","Select a file or folder."));
        return (Entry)files.SelectedItems[0];
    }
    bool Confirm(string message){
        return MessageBox.Show(this,message,"TVPushr",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
    }
    async Task Delete(){
        var item=Selected();
        string path=folder+"/"+item.Text;
        if(!Confirm(T("Удалить без возможности восстановления?\n\n","Permanently delete?\n\n")+path+T("\n\nУдаляются только файлы и пустые папки.","\n\nOnly files and empty folders can be deleted.")))return;
        await device.Shell(((bool)item.Tag?"rmdir -- ":"rm -- ")+ShellQuote(path));
        if(clipboard==path)clipboard=null;
        if(!(bool)item.Tag)await NotifyMedia(path);
        await LoadDir(folder);
    }
    async Task NewFolder(){
        using(var dialog=new Form{Text=T("Имя новой папки","New folder name"),ClientSize=new Size(390,85),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog}){
            var field=new TextBox{Left=12,Top=10,Width=365};
            var ok=new Button{Text=T("Создать","Create"),DialogResult=DialogResult.OK,Left=275,Top=43,Width=102};
            dialog.Controls.Add(field);dialog.Controls.Add(ok);dialog.AcceptButton=ok;
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            if(!Valid(field.Text))throw new IOException(T("Недопустимое имя папки.","Invalid folder name."));
            await device.Shell("mkdir -- "+ShellQuote(folder+"/"+field.Text));
            await LoadDir(folder);
        }
    }
    Task Take(bool move){
        clipboard=folder+"/"+Selected().Text; moving=move;
        status.Text=T("Перейдите в другую папку и нажмите «Вставить»  •  ","Open another folder and click Paste  •  ")+clipboard;
        return Task.FromResult(0);
    }
    static string FileCommand(string source,string target,bool move){
        if(!source.StartsWith(Home+"/",StringComparison.Ordinal) || !target.StartsWith(Home+"/",StringComparison.Ordinal)
            || source.Substring(Home.Length+1).Split('/').Any(x=>!Valid(x))
            || target.Substring(Home.Length+1).Split('/').Any(x=>!Valid(x))
            || (target+"/").StartsWith(source+"/",StringComparison.OrdinalIgnoreCase))
            throw new IOException(T("Выберите другую папку или имя.","Choose another folder or name."));
        return (move?"mv -nT -- ":"cp -R -P -n -T -- ")+ShellQuote(source)+" "+ShellQuote(target);
    }
    async Task Change(string source,string target,bool move){
        string cmd=FileCommand(source,target,move);
        string q=ShellQuote(target);
        if((await Read("if [ -e "+q+" ] || [ -L "+q+" ]; then echo exists; else echo free; fi")).Trim()!="free")
            throw new IOException(T("Имя уже занято.","Destination already exists."));
        status.Text=T("Выполняется операция…","Working…");
        await device.Shell(cmd);
        await device.Shell("test -e "+q+(move?" && test ! -e "+ShellQuote(source):""));
        if(move)clipboard=null;
        await LoadDir(folder);
    }
    async Task Paste(){
        if(clipboard==null)return;
        string target=folder+clipboard.Substring(clipboard.LastIndexOf('/'));
        if(moving && !Confirm(T("Переместить?\n","Move?\n")+clipboard+"\n→ "+target))return;
        await Change(clipboard,target,moving);
    }
    async Task RenameItem(){
        string old=Selected().Text;
        using(var dialog=new Form{Text=T("Новое имя","New name"),ClientSize=new Size(460,84),StartPosition=FormStartPosition.CenterParent,Font=Font}){
            var name=new TextBox{Text=old,Left=12,Top=10,Width=435};
            var ok=new Button{DialogResult=DialogResult.OK,Text="OK",Left=345,Top=43,Width=102,Height=32};
            dialog.Controls.Add(name);dialog.Controls.Add(ok);dialog.AcceptButton=ok;
            if(dialog.ShowDialog(this)!=DialogResult.OK || name.Text==old)return;
            if(!Valid(name.Text))throw new IOException(T("Недопустимое имя.","Invalid name."));
            await Change(folder+"/"+old,folder+"/"+name.Text,true);
        }
    }
}
