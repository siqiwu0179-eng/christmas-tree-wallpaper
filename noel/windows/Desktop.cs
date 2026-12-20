using System.Runtime.InteropServices;
using System.Text;

namespace Noel;

// Only create and position our own child window. Explorer remains in charge
// of its icons and native wallpaper and receives the original mouse events.
internal static class Desktop
{
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern nint FindWindow(string name, string? title);
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern nint FindWindowEx(nint parent, nint after, string name, string? title);
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern nint SendMessageTimeout(nint h, uint msg, nint wp, nint lp, uint flags, uint ms, out nint result);
    [DllImport("user32", CharSet=CharSet.Unicode, SetLastError=true)] static extern nint CreateWindowEx(uint ex, string cls, string title, uint style, int x, int y, int w, int h, nint parent, nint menu, nint instance, nint param);
    [DllImport("user32")] internal static extern bool DestroyWindow(nint h);
    [DllImport("user32")] internal static extern bool IsWindow(nint h);
    [DllImport("user32")] internal static extern nint GetParent(nint h);
    [DllImport("user32")] static extern nint GetWindow(nint h, uint cmd);
    [DllImport("user32")] static extern nint GetTopWindow(nint h);
    [DllImport("user32", EntryPoint="GetWindowLongW")] static extern uint GetStyle(nint h, int index);
    [DllImport("user32")] static extern bool SetLayeredWindowAttributes(nint h, uint key, byte alpha, uint flags);
    [DllImport("user32")] static extern bool SetWindowPos(nint h, nint after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32")] static extern bool ScreenToClient(nint h, ref Point point);
    [DllImport("user32")] static extern nint WindowFromPoint(Point p);
    [DllImport("user32")] static extern nint GetAncestor(nint h, uint flag);
    [DllImport("user32")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern int GetClassName(nint h, StringBuilder name, int max);
    [DllImport("oleacc")] static extern int AccessibleObjectFromPoint(Point p,
        [MarshalAs(UnmanagedType.Interface)] out Accessibility.IAccessible acc,
        [MarshalAs(UnmanagedType.Struct)] out object id);
    [DllImport("user32")] internal static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("user32")] static extern nint GetForegroundWindow();
    [DllImport("user32")] static extern bool GetWindowRect(nint h, out Rect rect);
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int L,T,R,B; }

    internal record struct Slot(nint Parent, nint DefView, nint Shell, bool Raised);
    internal static Slot Locate()
    {
        nint prog = FindWindow("Progman", null);
        if (prog == 0) return default;
        // Ask Explorer to separate icons from the wallpaper surface.
        SendMessageTimeout(prog, 0x052c, 0xD, 0, 2, 750, out _);
        SendMessageTimeout(prog, 0x052c, 0xD, 1, 2, 750, out _);
        nint view = FindWindowEx(prog, 0, "SHELLDLL_DefView", null);
        if (view != 0 && ((GetStyle(prog,-20) & 0x00200000) != 0 ||
                          FindWindowEx(prog,0,"WorkerW",null) != 0))
            return new(prog,view,prog,true); // Windows 11 raised desktop
        // Older shell: a sibling WorkerW immediately below the icon host.
        GetWindowThreadProcessId(prog, out var shellPid);
        int limit=4096;
        for (nint top=GetTopWindow(0); top!=0 && limit-- > 0; top=GetWindow(top,2))
        {
            view=FindWindowEx(top,0,"SHELLDLL_DefView",null);
            if (view==0) continue;
            nint worker=FindWindowEx(0,top,"WorkerW",null);
            if (worker==0) continue;
            GetWindowThreadProcessId(worker,out var pid);
            if (pid==shellPid) return new(worker,view,prog,false);
        }
        return default;
    }
    internal static nint Create(Slot slot, Rectangle bounds)
    {
        if (slot.Parent==0) throw new InvalidOperationException("无法定位 Windows 桌面。请确认资源管理器正在运行，然后重新打开。");
        const uint child=0x40000000, clipChildren=0x02000000, clipSiblings=0x04000000;
        const uint layered=0x80000, noActivate=0x08000000, tool=0x80;
        var h=CreateWindowEx(noActivate|tool|(slot.Raised ? layered : 0), "STATIC", "",
            child|clipChildren|clipSiblings, 0,0, bounds.Width,bounds.Height,slot.Parent,0,0,0);
        if (h==0) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        if ((slot.Raised && !SetLayeredWindowAttributes(h,0,255,2)) || !Place(h,slot,bounds))
        {
            DestroyWindow(h);
            throw new InvalidOperationException("桌面图层初始化失败，请重启星愿壁纸。");
        }
        return h;
    }
    internal static bool Place(nint h, Slot slot, Rectangle rect)
    {
        var p=rect.Location;
        if (!ScreenToClient(slot.Parent,ref p)) return false;
        return SetWindowPos(h,slot.Raised ? slot.DefView : 0,p.X,p.Y,rect.Width,rect.Height,0x0010|0x0040);
    }
    internal static bool BehindIcons(nint h, Slot slot) =>
        !slot.Raised || GetWindow(h,3)==slot.DefView;
    internal static bool Owned(nint h)
    {
        if (h==0 || !IsWindow(h)) return false;
        GetWindowThreadProcessId(h,out uint pid);
        return pid==Environment.ProcessId;
    }
    internal static bool Covered(Rectangle screen, Slot slot)
    {
        nint h=GetForegroundWindow();
        return h!=0 && h!=slot.Parent && h!=slot.Shell && h!=GetAncestor(slot.DefView,2)
            && GetWindowRect(h,out var r) && r.L<=screen.Left && r.T<=screen.Top &&
            r.R>=screen.Right && r.B>=screen.Bottom;
    }
    internal static bool DesktopAt(Point point,Slot slot,nint host,bool checkIcon)
    {
        nint h=WindowFromPoint(point);
        if (h==0) return false;
        nint root=GetAncestor(h,2);
        if (root!=slot.Shell && root!=slot.Parent && root!=GetAncestor(slot.DefView,2)) return false;
        if (!checkIcon || h==host || h==slot.Parent || h==slot.Shell) return true;
        var cls=new StringBuilder(100);
        GetClassName(h,cls,cls.Capacity);
        if (cls.ToString()!="SysListView32") return h==slot.DefView || GetParent(h)==host;
        // MSAA hit test only at click time. List items belong to Explorer.
        try
        {
            if (AccessibleObjectFromPoint(point,out var acc,out var id)==0 && acc!=null)
            {
                try { return Convert.ToInt32(acc.get_accRole(id)) != 0x22; }
                finally { if (Marshal.IsComObject(acc)) Marshal.ReleaseComObject(acc); }
            }
        }
        catch (COMException) { }
        catch (ArgumentException) { }
        catch (InvalidCastException) { }
        return true;
    }
    internal static bool Down(int key) => GetAsyncKeyState(key)<0;
    internal static bool Hit(Point p,Size size,int form)
    {
        bool portrait=size.Width<1.14*size.Height;
        double s=portrait ? Math.Min(size.Width/505d,size.Height/949d):Math.Min(size.Width/1350d,size.Height/760d);
        double x=Math.Abs(p.X-size.Width/2d)/s, y=(size.Height/2d-p.Y)/s+(portrait?92:0);
        return form switch {
            1=>x*x+y*y<240*240,
            2=>x<224 && Math.Abs(y)<235,
            3=>x<228 && Math.Abs(y)<201,
            _=>y > -289 && y<324 && x<Math.Max(36,182-y*0.29)
        };
    }
}
