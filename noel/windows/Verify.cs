using System.Drawing.Imaging;
using Microsoft.Web.WebView2.Core;

namespace Noel;

// Run the published EXE in an isolated test window. Never change the runner's wallpaper.
internal static class Verify
{
    static string folder=Path.Combine(Environment.CurrentDirectory,"checks");
    static void Note(string value)=>File.AppendAllText(Path.Combine(folder,"test.txt"),value+"\n");
    static void Require(bool ok,string step){ if(!ok)throw new InvalidOperationException(step); }
    internal static int Run()
    {
        Directory.CreateDirectory(folder);
        int result=1;
        using var shell=new Form{Text="Noel rendering check",ClientSize=new Size(900,510),StartPosition=FormStartPosition.Manual,Location=new Point(0,0)};
        shell.Shown+=async (_,_)=>{
            try {
                Note("Windows "+Environment.OSVersion+" | "+System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture);
                var env=await Program.EnvironmentFor("Test",true);
                Note("WebView2 "+env.BrowserVersionString);
                var rect=shell.RectangleToScreen(shell.ClientRectangle);
                // Exercise the layered child path separately from the ordinary host.
                using var iconLayer=new Panel{Size=new Size(2,2)};
                shell.Controls.Add(iconLayer);
                var layered=new Desktop.Slot(shell.Handle,iconLayer.Handle,shell.Handle,true);
                var surface=Desktop.Create(layered,rect);
                try {
                    Require(Desktop.Owned(surface)&&Desktop.GetParent(surface)==shell.Handle,"layered parent");
                    Require(Desktop.BehindIcons(surface,layered),"icon z-order");
                    Note("PASS: layered window beneath simulated icon layer");
                } finally { Desktop.DestroyWindow(surface); }
                if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true") {
                    var desktop=Desktop.Locate();
                    if (desktop.Parent==0) Note("No interactive Explorer desktop in runner session");
                    else {
                        var child=Desktop.Create(desktop,Screen.PrimaryScreen!.Bounds);
                        try { Note($"Explorer test: raised={desktop.Raised} attached={Desktop.GetParent(child)==desktop.Parent} order={Desktop.BehindIcons(child,desktop)}"); }
                        finally { Desktop.DestroyWindow(child); }
                    }
                }
                var slot=new Desktop.Slot(shell.Handle,shell.Handle,shell.Handle,false);
                using var scene=new Scene(slot,rect);
                await scene.Start(env);
                Require(scene.Ready&&!scene.Lost,"child attachment");
                var mid=new Point(rect.Width/2,rect.Height/2);
                for(int i=0;i<4;i++)
                    Require(Desktop.Hit(mid,rect.Size,i)&&!Desktop.Hit(Point.Empty,rect.Size,i),"hit testing");
                async Task<bool> Check(string js)=>await scene.Web.ExecuteScriptAsync(js)=="true";
                async Task Wait(string js){
                    long end=Environment.TickCount64+45000;
                    while (!await Check(js)){
                        if (Environment.TickCount64>end) throw new TimeoutException(js+" "+await scene.Web.ExecuteScriptAsync("[age,clock,from,to,frac,counter]"));
                        await Task.Delay(180);
                    }
                }
                async Task Capture(string name){
                    using var ms=new MemoryStream();
                    await scene.Web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,ms);
                    ms.Position=0;
                    using var bmp=new Bitmap(ms);
                    bmp.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
                    int bright=0;
                    for(int y=0;y<bmp.Height;y+=3)for(int x=bmp.Width*2/5;x<bmp.Width*3/5;x+=3){
                        Color p=bmp.GetPixel(x,y);
                        if (p.R>120 || p.G>125) bright++;
                    }
                    Require(bright>25,"missing rendered particles: "+name);
                    Note(name+" centre highlights="+bright+" "+await scene.Web.ExecuteScriptAsync("[from,to,words.textContent,counter]"));
                }
                await Wait("age>9.7");
                await Capture("tree");
                scene.Move(mid);
                await Wait("motes.length>0");
                scene.Pause(true);
                await Wait("paused");
                var before=await scene.Web.ExecuteScriptAsync("counter");
                await Task.Delay(450);
                Require(await scene.Web.ExecuteScriptAsync("counter")==before,"pause");
                scene.SetCode(false);
                await Wait("document.body.classList.contains('clean')");
                scene.SetCode(true);
                scene.Pause(false);
                await Wait("!paused && counter>"+before);
                string[] names={"snow","deer","heart","return"};
                for(int i=1;i<=4;i++){
                    scene.Click(mid);
                    await Wait($"from=={i%4}&&to==from&&frac===0");
                    await Task.Delay(260);
                    await Capture(names[i-1]);
                }
                scene.Replay();
                await Wait("age<2&&from==0");
                Require(await Check("skycanvas.getContext('webgl2').getError()==0"),"WebGL error");
                Note("PASS: isolated Win32 child, scene, click cycle, pause, code, pointer, replay");
                result=0;
            }catch(Exception ex){Note(ex.ToString());}
            finally{shell.Close();}
        };
        Application.Run(shell);
        return result;
    }
}
