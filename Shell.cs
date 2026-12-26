using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Forms=System.Windows.Forms;

internal sealed partial class Explorer
{
    Window window;
    TextBlock model,android,status,location,space;
    TextBox ip;
    ListBox files,log;
    ProgressBar meter,transfer;
    StackPanel nav;
    bool showingLog;
    public IntPtr Handle {get{return new WindowInteropHelper(window).Handle;}}
    System.Drawing.Font Font {get{return System.Drawing.SystemFonts.MessageBoxFont;}}
    System.Drawing.Color ForeColor{get{return dark?System.Drawing.Color.White:System.Drawing.Color.Black;}}
    System.Drawing.Color BackColor{get{return dark?System.Drawing.Color.FromArgb(22,25,34):System.Drawing.Color.WhiteSmoke;}}
    System.Drawing.Color Surface{get{return BackColor;}}
    class Entry {
        public string Text{get;set;}
        public bool Tag{get;set;}
        public string ToolTipText{get;set;}
        public string Kind{get;set;}
        public string Size{get;set;}
        public string Glyph{get;set;}
        public Entry(string name,bool dir,string length){
            Text=name;Tag=dir;ToolTipText=length;
            string ext=Path.GetExtension(name).TrimStart('.').ToLowerInvariant();
            Kind=dir?T("Папка","Folder"):ext==""?T("Файл","File"):ext.ToUpperInvariant();
            Size=dir?"":SizeText(long.Parse(length));
            Glyph=dir?"":new[]{"mp4","mkv","avi","webm","mov"}.Contains(ext)?"\uE8B2":
                new[]{"png","jpg","jpeg","webp"}.Contains(ext)?"\uEB9F":
                new[]{"mp3","ogg","wav","flac"}.Contains(ext)?"\uE8D6":"\uE8A5";
        }
    }
    static object Resource(string name){
        using(var stream=typeof(Explorer).Assembly.GetManifestResourceStream(name))
            return System.Windows.Markup.XamlReader.Load(stream);
    }
    TControl Get<TControl>(string name) where TControl:class{return (TControl)window.FindName(name);}
    Button Btn(string name){return Get<Button>(name);}
    void Bind(string name,Func<Task> task){Btn(name).Click+=delegate{Run(task);};}
    void Translate(DependencyObject node){
        var ui=node as FrameworkElement;
        if(ui!=null && ui.Tag is string){
            string[] words=((string)ui.Tag).Split('|');
            if(words.Length==2){
                if(ui is Button)((Button)ui).Content=T(words[0],words[1]);
                if(ui is TextBlock)((TextBlock)ui).Text=T(words[0],words[1]);
            }
        }
        foreach(var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>().ToArray())Translate(child);
    }
    void BuildShell(){
        window=(Window)Resource("Window.xaml");
        using(var icon=typeof(Explorer).Assembly.GetManifestResourceStream("TVPushr.ico")){
            window.Icon=System.Windows.Media.Imaging.BitmapFrame.Create(icon,
                System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,
                System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
        }
        Translate(window);
        Get<ContentControl>("logo").Content=Resource("Raccoon.xaml");
        Get<ContentControl>("hero").Content=Resource("Raccoon.xaml");
        ip=Get<TextBox>("ip");files=Get<ListBox>("files");log=Get<ListBox>("log");
        model=Get<TextBlock>("model");android=Get<TextBlock>("android");status=Get<TextBlock>("status");
        location=Get<TextBlock>("location");space=Get<TextBlock>("space");
        meter=Get<ProgressBar>("meter");transfer=Get<ProgressBar>("transfer");
        nav=Get<StackPanel>("nav");
        Shortcut("\uE80F",T("Все файлы","All files"),"");
        Shortcut("\uE896",T("Загрузки","Downloads"),"/Download");
        Shortcut("\uE8B2",T("Видео","Videos"),"/Movies");
        Shortcut("\uEB9F",T("Изображения","Pictures"),"/Pictures");
        Shortcut("\uE8D6",T("Музыка","Music"),"/Music");
        window.Closing+=(s,e)=>{
            e.Cancel=busy;
            if(cancel!=null && !closePending && Confirm(T("Остановить очередь и выйти?","Cancel queue and exit?"))){
                closePending=true;cancel.Cancel();
            }
        };
        Btn("cancel").Click+=delegate{if(cancel!=null)cancel.Cancel();};
        window.SourceInitialized+=delegate{Frame();};
        Btn("lang").Content=english?"RU":"EN";
        Bind("lang",()=>{english=!english;SaveOptions();restart=true;window.Dispatcher.BeginInvoke(new Action(window.Close));return Task.FromResult(0);});
        Bind("theme",()=>{dark=!dark;ApplyTheme();SaveOptions();return Task.FromResult(0);});
        Bind("connect",Connect);Bind("apps",Apps);Bind("find",Discover);
        Bind("adb",()=>{
            using(var d=new Forms.OpenFileDialog{Filter="Android Debug Bridge|adb.exe"})
                if(d.ShowDialog(this)==Forms.DialogResult.OK){exe=d.FileName;status.Text=exe;SaveOptions();}
            return Task.FromResult(0);
        });
        foreach(string name in new[]{"guide","help"})Btn(name).Click+=delegate{
            MessageBox.Show(window,english?EnglishGuide:Guide,T("Настройка телевизора","TV setup"));
        };
        ip.KeyDown+=(s,e)=>{if(e.Key==Key.Enter && device==null)Run(Connect);};
        Bind("mkdir",NewFolder);Bind("paste",Paste);Bind("download",Download);
        Bind("upload",async ()=>{
            using(var d=new Forms.OpenFileDialog{Multiselect=true})
                if(d.ShowDialog(this)==Forms.DialogResult.OK)await Upload(d.FileNames);
        });
        Bind("up",()=>LoadDir(folder==Home?Home:folder.Substring(0,folder.LastIndexOf('/'))));
        Bind("reload",()=>LoadDir(folder));
        Btn("history").Click+=delegate{showingLog=!showingLog;UpdateActions();};
        Btn("back").Click+=delegate{showingLog=false;UpdateActions();};
        Btn("more").Click+=delegate{Menu(Btn("more"));};
        files.PreviewMouseRightButtonUp+=(s,e)=>{Menu(files);e.Handled=true;};
        files.MouseDoubleClick+=(s,e)=>{if(ItemsControl.ContainerFromElement(files,e.OriginalSource as DependencyObject)!=null)Run(OpenItem);};
        files.KeyDown+=(s,e)=>{
            if(e.Key==Key.Enter)Run(OpenItem);
            if(e.Key==Key.F2)Run(RenameItem);
            if(e.Key==Key.Delete)Run(Delete);
            if(Keyboard.Modifiers==ModifierKeys.Control){
                if(e.Key==Key.C)Run(()=>Take(false));
                if(e.Key==Key.X)Run(()=>Take(true));
                if(e.Key==Key.V)Run(Paste);
            }
        };
        files.DragOver+=(s,e)=>{e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
        files.Drop+=(s,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop))Run(()=>Upload((string[])e.Data.GetData(DataFormats.FileDrop)));};
    }
    Task OpenItem(){var item=Selected();return item.Tag?LoadDir(folder+"/"+item.Text):Download();}
    void Shortcut(string glyph,string label,string suffix){
        var b=new Button{Tag=Home+suffix,HorizontalContentAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,4)};
        var row=new StackPanel{Orientation=Orientation.Horizontal};
        row.Children.Add(new TextBlock{FontFamily=new FontFamily("Segoe MDL2 Assets"),Text=glyph,Width=29,VerticalAlignment=VerticalAlignment.Center});
        row.Children.Add(new TextBlock{Text=label});
        b.Content=row;b.Click+=delegate{showingLog=false;Run(()=>LoadDir(Home+suffix));};
        nav.Children.Add(b);
    }
    void Command(ContextMenu menu,string label,Func<Task> task){
        var m=new MenuItem{Header=label,Padding=new Thickness(10,6,16,6),Foreground=window.Foreground,Background=window.Background};
        m.Click+=delegate{Run(task);};menu.Items.Add(m);
    }
    void Menu(FrameworkElement owner){
        var menu=new ContextMenu{PlacementTarget=owner,Background=window.Background,Foreground=window.Foreground};
        if(owner!=files)menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
        if(files.SelectedItem!=null){
            Command(menu,T("Открыть","Open"),OpenItem);
            Command(menu,T("Переименовать","Rename"),RenameItem);
            Command(menu,T("Копировать","Copy"),()=>Take(false));
            Command(menu,T("Вырезать","Cut"),()=>Take(true));
            Command(menu,T("Удалить","Delete"),Delete);
        }
        if(clipboard!=null)Command(menu,T("Вставить","Paste"),Paste);
        Command(menu,T("Новая папка","New folder"),NewFolder);
        Command(menu,T("Установить APK","Install APK"),Install);
        menu.IsOpen=true;
    }
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
    void Frame(){int on=dark?1:0;if(Handle!=IntPtr.Zero)DwmSetWindowAttribute(Handle,20,ref on,4);}
    void ApplyTheme(){
        var keys=new[]{"bg","panel","tile","fg","muted","accent","active"};
        var palette=dark?new[]{"#0B0E15","#151923","#242B38","#F8F9FC","#A9B2C4","#FF942F","#422D20"}:
            new[]{"#F2F4F8","#FFFFFF","#E9EDF4","#171E2D","#526279","#B34500","#FFE6D1"};
        for(int i=0;i<keys.Length;i++)window.Resources[keys[i]]=new BrushConverter().ConvertFromString(palette[i]);
        Btn("theme").Content=dark?T("☀  Светлая","☀  Light"):T("☾  Тёмная","☾  Dark");
        window.Resources["outline"]=dark?Brushes.White:Brushes.DarkSlateGray;
        Frame();UpdateActions();
    }
    static Visibility Show(bool flag){return flag?Visibility.Visible:Visibility.Collapsed;}
    void UpdateActions(){
        bool online=device!=null;
        if(!online)model.Text=T("Нет подключения","Disconnected");
        Get<System.Windows.Shapes.Ellipse>("dot").Fill=online?Brushes.MediumSeaGreen:(Brush)window.Resources["muted"];
        Get<TextBlock>("title").Text=showingLog?T("Передачи","Transfers"):T("Проводник","File explorer");
        Get<DockPanel>("browser").Visibility=Show(online&&!showingLog);
        Get<StackPanel>("welcome").Visibility=Show(!online&&!showingLog);
        Get<DockPanel>("journal").Visibility=Show(showingLog);
        Btn("connect").Content=online?T("Отключить","Disconnect"):T("Подключить","Connect");
        Btn("connect").Style=online?(Style)window.Resources[typeof(Button)]:(Style)window.Resources["primary"];
        Btn("apps").IsEnabled=nav.IsEnabled=online&&!busy;
        Btn("lang").IsEnabled=!busy&&!online;
        Btn("theme").IsEnabled=!busy;
        Btn("find").Visibility=Btn("adb").Visibility=Show(!online);
        ip.IsReadOnly=online;
        Get<DockPanel>("bar").IsEnabled=Get<DockPanel>("browser").IsEnabled=!busy;
        Btn("paste").Visibility=Show(clipboard!=null);
        Btn("up").IsEnabled=folder!=Home;
        foreach(Button b in nav.Children){
            bool active=online&&!showingLog && ((string)b.Tag==folder || ((string)b.Tag!=Home && folder.StartsWith(b.Tag+"/",StringComparison.Ordinal)));
            b.Background=active?(Brush)window.Resources["active"]:Brushes.Transparent;
            b.Foreground=(Brush)window.Resources[active?"accent":"fg"];
        }
    }
    async Task Identify(){
        model.Text=ip.Text;android.Text="Android TV";
        try{
            var data=(await Read("getprop ro.product.model; getprop ro.build.version.release")).Replace("\r","").Split('\n');
            if(data[0].Trim().Length>0)model.Text=data[0].Trim();
            if(data.Length>1)android.Text="Android "+data[1].Trim();
        }catch(IOException){}catch(InvalidOperationException){}catch(TimeoutException){}
    }
}
