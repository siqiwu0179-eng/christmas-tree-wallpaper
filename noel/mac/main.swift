import AppKit
import WebKit

// Thin non-activating input surface. The artwork stays below Finder.
final class StarTarget: NSView {
    var tapped: ((NSPoint) -> Void)?
    var start: NSPoint?
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
    override var mouseDownCanMoveWindow: Bool { false }
    override func draw(_ dirtyRect: NSRect) {
        NSColor(white: 0.06, alpha: 0.012).setFill()
        bounds.fill()
    }
    override func mouseDown(with event: NSEvent) {
        start = event.locationInWindow
    }
    override func mouseDragged(with event: NSEvent) {
        if let p=start, hypot(p.x-event.locationInWindow.x,p.y-event.locationInWindow.y)>6 { start=nil }
    }
    override func mouseUp(with event:NSEvent) {
        defer {start=nil}
        guard let p=start, let w=window,
              hypot(p.x-event.locationInWindow.x,p.y-event.locationInWindow.y)<=6,
              !event.modifierFlags.contains(.option) else{return}
        tapped?(w.convertPoint(toScreen:event.locationInWindow))
    }
}

final class Noel: NSObject, NSApplicationDelegate, WKNavigationDelegate, WKScriptMessageHandler {
    var background: NSWindow!
    var web: WKWebView!
    var overlay: NSPanel!
    let button=StarTarget()
    let menu=NSMenu()
    var status:NSStatusItem!
    var pauseItem:NSMenuItem!, clickItem:NSMenuItem!, codeItem:NSMenuItem!, stateItem:NSMenuItem!
    var ready=false, controls=true, paused=false, showCode=true
    var pointerTimer:Timer?
    var oldPoint:NSPoint?
    var priorForm = -1
    var failures=0
    let verify = ProcessInfo.processInfo.arguments.contains("--noel-check")
    let artworkLevel=Int(CGWindowLevelForKey(.desktopWindow))+1
    let clickLevel=Int(CGWindowLevelForKey(.desktopIconWindow))+1
    var scale:CGFloat=1
    var wallpaperRect=NSRect.zero
    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.setActivationPolicy(.accessory)
        setupMenu()
        let conf=WKWebViewConfiguration()
        conf.websiteDataStore = .nonPersistent()
        conf.userContentController.add(self,name:"noel")
        web=WKWebView(frame:NSRect(x:0,y:0,width:1024,height:720),configuration:conf)
        web.navigationDelegate=self
        web.allowsMagnification=false
        background=NSWindow(contentRect:web.frame,styleMask:.borderless,backing:.buffered,defer:false)
        background.contentView=web
        background.backgroundColor=NSColor(srgbRed:0.01,green:0.025,blue:0.08,alpha:1)
        background.ignoresMouseEvents=true
        background.level=NSWindow.Level(rawValue:artworkLevel)
        overlay=NSPanel(contentRect:.zero,styleMask:[.borderless,.nonactivatingPanel],backing:.buffered,defer:false)
        overlay.contentView=button
        overlay.backgroundColor = .clear
        overlay.isOpaque=false
        overlay.hidesOnDeactivate=false
        overlay.ignoresMouseEvents=true
        overlay.level=NSWindow.Level(rawValue:clickLevel)
        button.tapped = { [weak self] location in self?.trigger(location) }
        for win in [background!,overlay!] {
            win.isReleasedWhenClosed=false
            win.hasShadow=false
            win.isMovable=false
            win.animationBehavior = .none
            win.collectionBehavior=[.canJoinAllSpaces,.stationary,.ignoresCycle]
        }
        layout()
        NotificationCenter.default.addObserver(self,selector:#selector(layout),name:NSApplication.didChangeScreenParametersNotification,object:nil)
        for note in [NSWorkspace.didWakeNotification,NSWorkspace.screensDidWakeNotification,NSWorkspace.activeSpaceDidChangeNotification] {
            NSWorkspace.shared.notificationCenter.addObserver(self,selector:#selector(layout),name:note,object:nil)
        }
        loadArtwork()
        if verify {beginCheck()}
    }
    func loadArtwork(){
        ready=false
        priorForm = -1
        pointerTimer?.invalidate()
        overlay.orderOut(nil)
        stateItem.title="正在点亮圣诞树…"
        guard let url=Bundle.main.url(forResource:"Noel",withExtension:"html") else{failed("资源缺失");return}
        web.loadFileURL(url,allowingReadAccessTo:url)
    }
    func setupMenu(){
        status=NSStatusBar.system.statusItem(withLength:NSStatusItem.squareLength)
        status.button?.image=NSImage(systemSymbolName:"snowflake",accessibilityDescription:"星愿壁纸")
        status.button?.toolTip="星愿壁纸 · 点图案切换，按住 ⌥ 可操作下方文件"
        if status.button?.image == nil {status.button?.title="❄"}
        status.menu=menu
        menu.autoenablesItems=false
        stateItem=add("星愿壁纸",nil)
        menu.addItem(.separator())
        _=add("切换下一个图案",#selector(nextForm))
        _=add("重新点亮圣诞树",#selector(replay))
        pauseItem=add("暂停动画",#selector(togglePause))
        menu.addItem(.separator())
        clickItem=add("点击图案切换",#selector(toggleClick))
        clickItem.state = .on
        _=add("按住 ⌥ 可操作图案下方的文件",nil)
        codeItem=add("显示左侧代码",#selector(toggleCode))
        codeItem.state = .on
        menu.addItem(.separator())
        _=add("退出星愿壁纸",#selector(quit),"q")
    }
    func add(_ label:String,_ selector:Selector?,_ key:String="")->NSMenuItem {
        let item=NSMenuItem(title:label,action:selector,keyEquivalent:key)
        item.target=self
        item.isEnabled=selector != nil
        menu.addItem(item)
        return item
    }
    @objc func layout(){
        guard let screen=NSScreen.screens.first else{return}
        let r=screen.frame
        wallpaperRect=r
        let portrait=r.width/r.height<1.14
        scale=portrait ? min(r.width/505,r.height/949):min(r.width/1350,r.height/760)
        background.setFrame(r,display:true)
        background.orderFrontRegardless()
        let w=scale*480, h=scale*648
        let center=r.midY-(portrait ? scale*92:0)
        overlay.setFrame(NSRect(x:r.midX-w/2,y:center-h/2,width:w,height:h),display:true)
        oldPoint=nil
        refreshControl()
    }
    func refreshControl(){
        pointerTimer?.invalidate()
        pointerTimer=nil
        overlay.ignoresMouseEvents=true
        button.start=nil
        if ready && controls && !paused {
            overlay.orderFrontRegardless()
            trackMouse()
            let timer=Timer(timeInterval:1/30,repeats:true){ [weak self] _ in self?.trackMouse() }
            timer.tolerance=0.006
            RunLoop.main.add(timer,forMode:.common)
            pointerTimer=timer
        }else{overlay.orderOut(nil)}
    }
    // Match the four silhouettes so the desktop around them stays usable.
    func contains(_ point:NSPoint)->Bool {
        let x=abs(point.x-overlay.frame.midX)/scale
        let y=(overlay.frame.midY-point.y)/scale
        switch priorForm {
        case 1: return hypot(x,y)<240
        case 2: return x<224 && abs(y)<235
        case 3: return x<228 && abs(y)<201
        default: return y > -289 && y<324 && x<max(36,182-y*0.29)
        }
    }
    func setBypass(_ requested:Bool){
        if requested {
            button.start=nil
            if overlay.isVisible {overlay.ignoresMouseEvents=true;overlay.orderOut(nil)}
        } else if !overlay.isVisible && controls && ready && !paused {
            overlay.orderFrontRegardless()
        }
    }
    func trackMouse(){
        let p=NSEvent.mouseLocation
        let bypass = !NSEvent.modifierFlags.intersection([.option,.command,.control,.shift]).isEmpty
        setBypass(bypass)
        let ignore = bypass || !contains(p)
        if overlay.ignoresMouseEvents != ignore, button.start == nil {overlay.ignoresMouseEvents=ignore}
        guard p != oldPoint, wallpaperRect.contains(p), background.occlusionState.contains(.visible),
              !bypass, NSEvent.pressedMouseButtons==0 else{return}
        oldPoint=p
        let id=NSWindow.windowNumber(at:p,belowWindowWithWindowNumber:0)
        if id>0 && id != overlay.windowNumber && id != background.windowNumber {
            guard let rows=CGWindowListCopyWindowInfo(.optionIncludingWindow,CGWindowID(id)) as? [[String:Any]],
                  let top=rows.first?[kCGWindowLayer as String] as? Int,
                  top<=clickLevel else{return}
        }
        let local=localPoint(p)
        js("trail({clientX:\(local.x),clientY:\(local.y)},false)")
    }
    func localPoint(_ p:NSPoint)->NSPoint { NSPoint(x:p.x-wallpaperRect.minX,y:wallpaperRect.maxY-p.y) }
    func trigger(_ point:NSPoint){
        guard ready && controls && !paused && contains(point) else{return}
        let local=localPoint(point)
        js("clickAt(\(local.x),\(local.y))")
    }
    func js(_ source:String){
        web.evaluateJavaScript(source+";void 0",completionHandler:nil)
    }
    @objc func nextForm(){
        if !ready {loadArtwork();return}
        if paused {togglePause()}
        js("change(1)")
    }
    @objc func replay(){
        if !ready {loadArtwork();return}
        if paused {togglePause()}
        js("reset()")
    }
    @objc func togglePause(){
        guard ready else{return}
        paused.toggle()
        pauseItem.title=paused ? "继续动画":"暂停动画"
        js("setPaused(\(paused))")
        refreshControl()
    }
    @objc func toggleClick(){
        controls.toggle()
        clickItem.state=controls ? .on:.off
        refreshControl()
    }
    @objc func toggleCode(){
        showCode.toggle()
        codeItem.state=showCode ? .on:.off
        js("document.body.classList.toggle('clean',\(!showCode))")
    }
    @objc func quit(){NSApp.terminate(nil)}
    func applicationShouldHandleReopen(_ sender:NSApplication,hasVisibleWindows flag:Bool)->Bool {
        status.button?.performClick(nil)
        return true
    }
    func applicationWillTerminate(_ notification: Notification){
        pointerTimer?.invalidate()
        overlay?.orderOut(nil)
        background?.orderOut(nil)
        web?.configuration.userContentController.removeScriptMessageHandler(forName:"noel")
        NSStatusBar.system.removeStatusItem(status)
    }
    func failed(_ message:String){
        stateItem.title="未能加载壁纸 · 选择重新点亮可重试"
        ready=false
        refreshControl()
        background.orderOut(nil)
        if verify {logCheck(message)}
    }
    func userContentController(_ userContentController:WKUserContentController,didReceive message:WKScriptMessage){
        guard message.frameInfo.isMainFrame,let text=message.body as? String else{return}
        if text=="ready"{
            ready=true
            background.orderFrontRegardless()
            if paused {js("setPaused(true)")}
            if !showCode {js("document.body.classList.add('clean')")}
            refreshControl()
        }else if text.hasPrefix("form "),let id=Int(text.dropFirst(5)),(0...3).contains(id){
            priorForm=id
            stateItem.title="星愿壁纸 · "+["圣诞树","雪花","驯鹿","爱心"][id]
        }else if text.hasPrefix("error"){failed(text)}
    }
    func webViewWebContentProcessDidTerminate(_ webView:WKWebView){
        failures+=1
        if failures<=2 {loadArtwork()} else {failed("WebContent exited")}
    }
    func webView(_ webView:WKWebView,didFail navigation:WKNavigation!,withError error:Error){failed(error.localizedDescription)}
    func webView(_ webView:WKWebView,didFailProvisionalNavigation navigation:WKNavigation!,withError error:Error){failed(error.localizedDescription)}
}
let app=NSApplication.shared
let delegate=Noel()
app.delegate=delegate
app.run()
