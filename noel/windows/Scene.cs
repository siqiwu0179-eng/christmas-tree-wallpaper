using Microsoft.Web.WebView2.Core;
using System.Reflection;

namespace Noel;

internal sealed class Scene : IDisposable
{
    static readonly string[] Names=["圣诞树","雪花","驯鹿","爱心"];
    readonly Desktop.Slot slot;
    readonly nint surface;
    internal Rectangle Bounds { get; }
    CoreWebView2Controller? controller;
    internal CoreWebView2 Web => controller!.CoreWebView2;
    internal bool Ready { get; private set; }
    internal int FormId { get; private set; }
    internal bool Paused { get; private set; }
    internal bool Interactive=true;
    internal bool CodeVisible=true;
    internal string Name=>Names[FormId];
    internal bool Lost => !Desktop.Owned(surface) || Desktop.GetParent(surface)!=slot.Parent
        || !Desktop.IsWindow(slot.DefView);
    internal bool Obscured => Desktop.Covered(Bounds,slot);
    internal string? Failure;
    bool disposed, pressed;
    Point? last, down;
    long lastMove;
    readonly TaskCompletionSource readySignal=new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal Scene(Desktop.Slot target,Rectangle rect)
    {
        slot=target;
        Bounds=rect;
        surface=Desktop.Create(slot,rect);
    }
    internal async Task Start(CoreWebView2Environment environment)
    {
        var c=await environment.CreateCoreWebView2ControllerAsync(surface);
        if (disposed) { c.Close(); return; }
        controller=c;
        c.Bounds=new Rectangle(Point.Empty,Bounds.Size);
        c.IsVisible=true;
        c.ShouldDetectMonitorScaleChanges=true;
        var prefs=Web.Settings;
        prefs.AreDevToolsEnabled=false;
        prefs.AreDefaultContextMenusEnabled=false;
        prefs.IsStatusBarEnabled=false;
        prefs.IsZoomControlEnabled=false;
        prefs.AreBrowserAcceleratorKeysEnabled=false;
        prefs.AreHostObjectsAllowed=false;
        Web.NewWindowRequested+=(_,e)=>e.Handled=true;
        Web.PermissionRequested+=(_,e)=>e.State=CoreWebView2PermissionState.Deny;
        Web.NavigationStarting+=(_,e)=>{ if (e.Uri!="about:blank" && !e.Uri.StartsWith("data:text/html",StringComparison.OrdinalIgnoreCase)) e.Cancel=true; };
        Web.ProcessFailed+=(_,e)=>{ if (!disposed) Fail("网页进程已退出 "+e.ProcessFailedKind); };
        Web.WebMessageReceived+=(_,e)=>{
            string msg=e.TryGetWebMessageAsString();
            if (msg=="ready") {
                Ready=true;
                readySignal.TrySetResult();
            } else if (msg.StartsWith("form ") && int.TryParse(msg[5..],out var n) && n>=0 && n<4)
                FormId=n;
            else if (msg.StartsWith("error ")) Fail(msg[6..]);
        };
        using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Scene.html")!;
        using var reader=new StreamReader(stream);
        Web.NavigateToString(reader.ReadToEnd());
        await readySignal.Task.WaitAsync(TimeSpan.FromSeconds(35));
        if (!disposed) SetCode(CodeVisible);
    }
    void Fail(string message)
    {
        Failure=message;
        readySignal.TrySetException(new InvalidOperationException(message));
    }
    internal void Send(string script)
    {
        if (!Ready || disposed) return;
        _=Dispatch(script);
    }
    async Task Dispatch(string script)
    {
        try { await Web.ExecuteScriptAsync(script); }
        catch (Exception e) { if (!disposed) Fail(e.Message); }
    }
    internal void Pause(bool value)
    {
        if (!Ready || value==Paused) return;
        Paused=value;
        down=null;
        Send("setPaused("+(value?"true":"false")+")");
    }
    internal void SetCode(bool value)
    {
        CodeVisible=value;
        Send("document.body.classList.toggle('clean',"+(value?"false":"true")+")");
    }
    internal void Next()=>Send("change(1)");
    internal void Replay()=>Send("reset()");
    internal void Click(Point p)=>Send($"clickAt({p.X}*innerWidth/{Bounds.Width},{p.Y}*innerHeight/{Bounds.Height})");
    internal void Move(Point p)=>Send($"trail({{clientX:{p.X}*innerWidth/{Bounds.Width},clientY:{p.Y}*innerHeight/{Bounds.Height}}},false)");
    internal void Poll()
    {
        if (disposed || !Ready || Paused || !Interactive) {down=null;pressed=false;return;}
        Point screen=Cursor.Position;
        bool held=Desktop.Down(1), transition=pressed!=held;
        pressed=held;
        if (!transition && last==screen) return;
        var p=new Point(screen.X-Bounds.Left,screen.Y-Bounds.Top);
        if (!Bounds.Contains(screen) || Desktop.Down(0x12) || Desktop.Down(0x11) || Desktop.Down(0x10))
        { down=null;last=screen;return; }
        if (down is Point a && (Math.Abs(a.X-p.X)>6 || Math.Abs(a.Y-p.Y)>6)) down=null;
        if (transition) {
            bool hit=Desktop.Hit(p,Bounds.Size,FormId) && Desktop.DesktopAt(screen,slot,surface,true);
            if (held) down=hit?p:null;
            else {
                if (down!=null && hit) Click(p);
                down=null;
            }
        }
        if (!held && Environment.TickCount64-lastMove>=30 && last!=screen) {
            lastMove=Environment.TickCount64;
            if (Desktop.DesktopAt(screen,slot,surface,false)) Move(p);
            last=screen;
        }
    }
    internal void MaintainOrder(){
        if (!Lost && !Desktop.BehindIcons(surface,slot)) {
            Desktop.Place(surface,slot,Bounds);
            controller?.NotifyParentWindowPositionChanged();
        }
    }
    public void Dispose()
    {
        disposed=true;
        Ready=false;
        try { controller?.Close(); } catch (Exception) { /* Explorer already destroyed its child. */ }
        if (Desktop.Owned(surface)) Desktop.DestroyWindow(surface);
    }
}
