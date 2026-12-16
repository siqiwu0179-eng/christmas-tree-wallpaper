import AppKit
import WebKit
// Self-check runs only on explicit request. All synthetic clicks are delivered
// directly to this app's own window. It never generates system-wide input.
extension Noel {
    var checkDir:URL { Bundle.main.bundleURL.deletingLastPathComponent().appendingPathComponent("noel/mac/checks") }
    func logCheck(_ s:String){
        let url=checkDir.appendingPathComponent("result.log")
        let prior=(try? String(contentsOf:url,encoding:.utf8)) ?? ""
        try? (prior+s+"\n").write(to:url,atomically:true,encoding:.utf8)
    }
    func snapshot(_ label:String) {
        let conf=WKSnapshotConfiguration()
        conf.snapshotWidth=1000
        web.takeSnapshot(with:conf) { img,error in
            if let data=img?.tiffRepresentation,let bmp=NSBitmapImageRep(data:data),
               let jpeg=bmp.representation(using:.jpeg,properties:[.compressionFactor:0.9]){
                try? jpeg.write(to:self.checkDir.appendingPathComponent(label+".jpg"))
            } else {self.logCheck("snapshot \(String(describing:error))")}
        }
    }
    func sample(_ label:String){
        web.evaluateJavaScript("JSON.stringify({form:from,dest:to,seconds:clock,frames:counter,shape:words.textContent,paused,doc:document.visibilityState,code:!document.body.classList.contains('clean'),webgl:!!skycanvas.getContext('webgl2'),glError:skycanvas.getContext('webgl2').getError()})"){ data, error in
            self.logCheck(label+" "+(data as? String ?? String(describing:error)))
        }
    }
    func simulateClick(){
        let at=NSPoint(x:button.bounds.midX,y:button.bounds.midY)
        for kind in [NSEvent.EventType.leftMouseDown,.leftMouseUp] {
            guard let e=NSEvent.mouseEvent(with:kind,location:at,modifierFlags:[],timestamp:ProcessInfo.processInfo.systemUptime,windowNumber:overlay.windowNumber,context:nil,eventNumber:1,clickCount:1,pressure:1) else{return}
            overlay.sendEvent(e)
        }
    }
    func testRouting(){
        let p=NSPoint(x:wallpaperRect.midX,y:wallpaperRect.midY)
        let wasIgnoring=overlay.ignoresMouseEvents
        overlay.ignoresMouseEvents=false
        // Query at the actual centre below app windows, without moving the pointer.
        var key=0
        var found=false
        for _ in 0..<80 {
            let n=NSWindow.windowNumber(at:p,belowWindowWithWindowNumber:key)
            if n<=0 || n==key {break}
            if n==overlay.windowNumber {found=true;break}
            key=n
        }
        let targetID=overlay.windowNumber
        let preceding=key
        pointerTimer?.invalidate()
        setBypass(true)
        logCheck("Window server target in hit path: "+String(found))
        DispatchQueue.main.asyncAfter(deadline:.now()+0.20){ [self] in
            let n=NSWindow.windowNumber(at:p,belowWindowWithWindowNumber:preceding)
            let current=CGWindowListCopyWindowInfo(.optionOnScreenOnly,kCGNullWindowID) as? [[String:Any]] ?? []
            let onscreen=current.contains(where:{($0[kCGWindowNumber as String] as? Int)==targetID})
            let pass=n != targetID && !onscreen && !overlay.isVisible
            logCheck("desktop bypass="+String(pass)+"; still in window list="+String(onscreen)+"; visible="+String(overlay.isVisible)+"; same hit="+String(n==targetID))
            setBypass(false)
            overlay.ignoresMouseEvents=wasIgnoring
            refreshControl()
        }
    }
    func beginCheck(){
        try? "Started\n".write(to:checkDir.appendingPathComponent("result.log"),atomically:true,encoding:.utf8)
        func after(_ time:Double,_ f:@escaping ()->Void){DispatchQueue.main.asyncAfter(deadline:.now()+time,execute:f)}
        if ProcessInfo.processInfo.arguments.contains("--target-only"){
            after(3){ [self] in
                logCheck("ready=\(ready), overlay=\(overlay.isVisible), level=\(background.level.rawValue)")
                testRouting()
                sample("startup")
                after(0.36){[self] in simulateClick()}
            }
            after(6.2){ [self] in sample("after click") }
            after(7){ [self] in quit() }
            return
        }
        after(2){ [self] in
            logCheck("ready \(ready), levels \(background.level.rawValue), \(overlay.level.rawValue), visible \(background.occlusionState.rawValue), size \(wallpaperRect), target \(overlay.frame), hit \(contains(NSPoint(x:wallpaperRect.midX,y:wallpaperRect.midY))), corner \(contains(.zero))")
            sample("start")
            if ready && !background.occlusionState.contains(.visible){
                logCheck("fully occluded, checking in temporary preview")
                background.level = .normal
                background.setFrame(NSRect(x:80,y:80,width:840,height:520),display:true)
                background.orderFrontRegardless()
            }
        }
        after(5){[self] in sample("growing");testRouting()}
        after(11.8){[self] in sample("pine");snapshot("wall-tree")}
        for i in 0..<4{
            let t=12.5+Double(i)*3.3
            after(t){[self] in simulateClick()}
            after(t+2.9){[self] in sample("tap\(i+1)");snapshot("wall-\(i+1)")}
        }
        after(26){[self] in togglePause();toggleCode();sample("pause")}
        after(27){[self] in sample("still");toggleCode();togglePause();toggleClick();logCheck("click-through \(!overlay.isVisible)");toggleClick()}
        after(28){[self] in sample("resume")}
        after(30){[self] in sample("resumed-3s");simulateClick()}
        after(33){[self] in sample("resumed-tap")}
        after(34){[self] in logCheck("quitting");quit()}
    }
}
