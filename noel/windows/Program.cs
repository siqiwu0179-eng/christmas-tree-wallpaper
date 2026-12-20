using Microsoft.Web.WebView2.Core;

namespace Noel;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Contains("--self-test")) return Verify.Run();
        using var singleton=new Mutex(true,@"Local\Siqi.NoelDesktop.Win64",out bool first);
        if (!first) {
            MessageBox.Show("星愿壁纸已在运行。右键单击任务栏通知区域的圣诞树图标可暂停或退出。","星愿壁纸");
            return 0;
        }
        using var app=new Wallpaper();
        Application.Run(app);
        return 0;
    }
    internal static Task<CoreWebView2Environment> EnvironmentFor(string profile,bool test)
    {
        var options=new CoreWebView2EnvironmentOptions();
        // A hosted Windows builder has no physical GPU. Never override GPU policy on user desktops.
        if (test) options.AdditionalBrowserArguments="--use-angle=swiftshader --enable-unsafe-swiftshader --disable-background-timer-throttling --disable-renderer-backgrounding";
        return CoreWebView2Environment.CreateAsync(null,Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Siqi","Noel",profile),options);
    }
}

internal sealed class Wallpaper : ApplicationContext
{
    readonly NotifyIcon tray;
    readonly ContextMenuStrip menu=new();
    readonly ToolStripMenuItem title=new("星愿壁纸 · 正在点亮…"){Enabled=false};
    readonly System.Windows.Forms.Timer timer=new(){Interval=16};
    CoreWebView2Environment? environment;
    Scene? scene;
    bool loading, closing, paused, showCode=true, clicks=true;
    long nextCheck;
    int tries;
    readonly ToolStripMenuItem pauseItem=new("暂停动画");

    public Wallpaper()
    {
        menu.Items.Add(title);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("切换下一个图案",null,(_,_)=>{ Resume(); scene?.Next(); });
        menu.Items.Add("重新点亮圣诞树",null,(_,_)=>{ Resume(); scene?.Replay(); });
        pauseItem.Click+=(_,_)=>{paused=!paused;UpdatePause();};
        menu.Items.Add(pauseItem);
        menu.Items.Add(new ToolStripSeparator());
        Toggle("点击图案切换",on=>{clicks=on;if(scene!=null)scene.Interactive=on;});
        menu.Items.Add(new ToolStripMenuItem("按住 Alt 暂停壁纸交互"){Enabled=false});
        Toggle("显示左侧代码",on=>{showCode=on;scene?.SetCode(on);});
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出星愿壁纸",null,(_,_)=>ExitThread());
        tray=new NotifyIcon{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application,
            Text="星愿壁纸 · 右键打开菜单",ContextMenuStrip=menu,Visible=true};
        tray.MouseClick+=(_,e)=>{if(e.Button==MouseButtons.Left){Resume();scene?.Next();}};
        timer.Tick+=Tick;
        timer.Start();
    }
    void Toggle(string text,Action<bool> action)
    {
        var item=new ToolStripMenuItem(text){Checked=true,CheckOnClick=true};
        item.CheckedChanged+=(_,_)=>action(item.Checked);
        menu.Items.Add(item);
    }
    void Resume(){paused=false;UpdatePause();}
    void UpdatePause(){
        pauseItem.Text=paused?"继续动画":"暂停动画";
        scene?.Pause(paused || scene.Obscured);
    }
    async void Tick(object? sender,EventArgs args)
    {
        if (loading || closing) return;
        try {
            long now=Environment.TickCount64;
            if (now>=nextCheck) {
                nextCheck=now+1200;
                var screen=Screen.PrimaryScreen?.Bounds ?? throw new InvalidOperationException("找不到主显示器。");
                if (scene==null || scene.Lost || scene.Bounds!=screen || scene.Failure!=null) {
                    loading=true;
                    try {
                        if (scene?.Failure!=null) environment=null;
                        scene?.Dispose();
                        scene=null;
                        var slot=Desktop.Locate();
                        environment ??= await Program.EnvironmentFor("WebView2",false);
                        if (closing) return;
                        scene=new Scene(slot,screen){Interactive=clicks, CodeVisible=showCode};
                        await scene.Start(environment);
                        if (closing) return;
                        tries=0;
                    }
                    finally { loading=false; }
                }
                scene.MaintainOrder();
                UpdatePause();
                title.Text="星愿壁纸 · "+scene.Name;
                timer.Interval=scene.Paused||!clicks?240:16;
            }
            scene?.Poll();
        }
        catch (Exception ex) {
            if (closing) return;
            scene?.Dispose();scene=null;
            if (ex is not WebView2RuntimeNotFoundException && ++tries<3) {
                nextCheck=Environment.TickCount64+2100;
                title.Text="正在重新连接桌面…";
                return;
            }
            timer.Stop();
            string info=ex is WebView2RuntimeNotFoundException
                ? "此电脑缺少 Microsoft Edge WebView2 运行时。请从微软官网安装后重新打开。"
                : "无法运行动态壁纸。请确认正在使用 Windows 桌面，且 WebView2 支持 WebGL 2。\n\n"+ex.Message;
            MessageBox.Show(info,"星愿壁纸",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            ExitThread();
        }
    }
    protected override void ExitThreadCore()
    {
        closing=true;timer.Stop();tray.Visible=false;
        scene?.Dispose();scene=null;
        tray.Dispose();menu.Dispose();timer.Dispose();
        base.ExitThreadCore();
    }
}
