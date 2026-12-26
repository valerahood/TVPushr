using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed partial class Explorer
{
    CancellationTokenSource cancel;
    bool closePending;
    async Task NotifyMedia(string path){
        try{if(await device.Scan(path))return;}
        catch(Exception){}
        log.Items.Add("⚠ "+T("Не подтверждено обновление медиатеки: ","Media scan unconfirmed: ")+path);
    }
    async Task<bool> Recover(){
        try{
            var state=await device.ForDevice("get-state");
            if(state.Code==0 && state.Output.Trim()=="device")return false;
        }catch(OperationCanceledException){throw;}catch(Exception){}
        status.Text=T("Восстанавливаю подключение…","Reconnecting…");
        try{
            await device.Run("connect",device.Address);
            for(int i=0;i<3;i++){
                var state=await device.ForDevice("get-state");
                if(state.Code==0 && state.Output.Trim()=="device")return true;
                await Task.Delay(750,device.Token);
            }
        }catch(OperationCanceledException){throw;}catch(Exception){}
        return false;
    }
    Task Upload(string[] paths){return ProcessBatch(paths,null,false);}
    async Task Download(){
        var item=Selected();
        if(item.Tag)throw new IOException(T("Выберите файл.","Select a file."));
        using(var dialog=new SaveFileDialog{FileName=item.Text.IndexOfAny(Path.GetInvalidFileNameChars())<0?item.Text:"download",OverwritePrompt=true}){
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            await ProcessBatch(new[]{folder+"/"+item.Text},dialog.FileName,File.Exists(dialog.FileName));
        }
    }
    async Task ProcessBatch(string[] paths,string destination,bool overwrite){
        bool upload=destination==null;
        string target=folder;
        var pending=paths.ToArray();
        cancel=new CancellationTokenSource();
        device.Token=cancel.Token;
        Btn("cancel").Visibility=Show(true);
        transfer.Visibility=Show(true);
        bool stopped=false;
        try{
            while(pending.Length>0){
                var queue=new TransferQueue();
                var failed=new System.Collections.Generic.List<string>();
                int start=log.Items.Count;
                string prefix="";
                foreach(string path in pending)log.Items.Add("◷   "+Path.GetFileName(path));
                int index=0;
                var service=new TransferService(device,message=>status.Text=prefix+message);
                service.Report=(value,message)=>{transfer.Value=value;status.Text=prefix+message;};
                try{
                    await queue.Run(pending,async path=>{
                        string name=Path.GetFileName(path);
                        if(!upload){
                            await service.Download(path,destination,overwrite);
                            return true;
                        }
                        if(!Valid(name)||!File.Exists(path))throw new IOException(T("Выберите обычный файл.","Select a regular file."));
                        string remote=target+"/"+name;
                        bool saved=await service.Upload(path,remote,p=>Confirm(T("Заменить файл на ТВ?\n","Replace file on TV?\n")+p));
                        if(saved)await NotifyMedia(remote);
                        return saved;
                    },Recover,(path,phase,error)=>{
                        string state=phase==TransferState.Running?"…":phase==TransferState.Retrying?"↻":
                            phase==TransferState.Completed?"✓":phase==TransferState.Skipped?"–":"× "+error;
                        string label=(upload?"↑  ":"↓  ")+Path.GetFileName(path);
                        log.Items[start+index]=state+"   "+label;
                        if(phase==TransferState.Running || phase==TransferState.Retrying){
                            transfer.Value=0;
                            prefix=(index+1)+"/"+pending.Length+"    "+label+"    ";
                            status.Text=prefix+state;
                            log.ScrollIntoView(log.Items[start+index]);
                        }else{
                            if(phase==TransferState.Failed)failed.Add(path);
                            transfer.Value=phase==TransferState.Completed?1000:0;
                            index++;
                        }
                    },cancel.Token);
                }finally{
                    for(;index<pending.Length;index++)log.Items[start+index]=T("Отменено   ","Cancelled   ")+Path.GetFileName(pending[index]);
                }
                string summary=T("Готово: ","Completed: ")+queue.Completed+T("   Пропущено: ","   Skipped: ")+queue.Skipped+T("   Ошибок: ","   Failed: ")+queue.Failed;
                status.Text=summary;
                if(failed.Count==0 || !Confirm(summary+T("\nПодробности в «Передачах». Повторить неудачные?","\nSee Transfers for details. Retry failed files?")))break;
                pending=failed.ToArray();
            }
        }catch(OperationCanceledException){stopped=true;}
        finally{
            device.Token=CancellationToken.None;
            cancel.Dispose();cancel=null;
            Btn("cancel").Visibility=transfer.Visibility=Show(false);
        }
        if(stopped)status.Text=T("Очередь остановлена. Подробности в «Передачах».","Queue stopped. See Transfers for details.");
        if(upload && !closePending && !stopped){
                string summary=status.Text;
                try{await LoadDir(target);status.Text=summary;}
                catch(Exception e){status.Text=summary+" • "+e.Message;}
        }
    }
}
