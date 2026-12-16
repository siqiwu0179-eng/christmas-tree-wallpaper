import AppKit
func path(_ points: [CGPoint], close:Bool=false) -> NSBezierPath {
    let p = NSBezierPath()
    p.move(to: points[0])
    for v in points.dropFirst() {p.line(to: v)}
    if close { p.close() }
    return p
}
func rgb(_ value:Int, _ alpha:CGFloat=1) -> NSColor {
    NSColor(srgbRed: CGFloat((value>>16)&255)/255, green: CGFloat((value>>8)&255)/255,
            blue: CGFloat(value&255)/255, alpha: alpha)
}
func star(_ x: CGFloat, _ y:CGFloat, _ r:CGFloat, _ n:Int, _ color:NSColor) {
    var v:[CGPoint] = []
    for i in 0..<(2*n) {
        let a=CGFloat(i)*CGFloat.pi/CGFloat(n), l=i%2==0 ? r:r*(n==5 ? 0.49:0.17)
        v.append(CGPoint(x:x+sin(a)*l,y:y+cos(a)*l))
    }
    color.setFill(); path(v,close:true).fill()
}
func render(_ size:Int, _ name:String) {
    let image=NSBitmapImageRep(bitmapDataPlanes:nil,pixelsWide:size,pixelsHigh:size,bitsPerSample:8,samplesPerPixel:4,hasAlpha:true,isPlanar:false,colorSpaceName:.deviceRGB,bytesPerRow:0,bitsPerPixel:0)!
    NSGraphicsContext.saveGraphicsState()
    NSGraphicsContext.current=NSGraphicsContext(bitmapImageRep:image)!
    let context=NSGraphicsContext.current!.cgContext
    context.scaleBy(x:CGFloat(size)/1024,y:CGFloat(size)/1024)
    let rect=NSRect(x:96,y:96,width:832,height:832)
    let base=NSBezierPath(roundedRect:rect,xRadius:188,yRadius:188)
    NSGradient(colors:[rgb(0x071126),rgb(0x124157),rgb(0x061128)])!.draw(in:base,angle:85)
    base.addClip()
    NSGradient(starting:rgb(0x57e4db,0.52),ending:rgb(0x2ac2c9,0))!.draw(fromCenter:NSPoint(x:472,y:700),radius:0,toCenter:NSPoint(x:472,y:700),radius:390,options:[])
    for i in 0..<78 {
        let x=CGFloat((i*139)%754+133),y=CGFloat((i*i*53+73*i)%690+184)
        star(x,y,CGFloat(3+i%7),4,rgb(0xd1f6ff,0.62))
    }
    for i in 0..<5 {
        let y=CGFloat(670-99*i),width=CGFloat(84+i*42)
        var v:[CGPoint]=[]
        for j in 0...80 {
            let k=CGFloat(j)/40-1
            v.append(CGPoint(x:512+k*width,y:y+45-abs(k)*117+27*pow(k,6)))
        }
        for j in (0...80).reversed(){
            let k=CGFloat(j)/40-1
            v.append(CGPoint(x:512+k*width,y:y-62-abs(k)*10+27*pow(k,6)))
        }
        let branch=path(v,close:true)
        NSGradient(starting:rgb(0x64a8b8),ending:rgb(0xe2fff7))!.draw(in:branch,angle:90)
    }
    for i in 0..<4 {
        let t=CGFloat(i),x=CGFloat(485+(i%2)*56),y=CGFloat(583-100*i)
        let dot=NSBezierPath(ovalIn:NSRect(x:x+(i%2==0 ? -1:1)*(47+t*23),y:y,width:42,height:42))
        rgb(0xed5068).setFill();dot.fill()
    }
    star(512,756,91,5,rgb(0xffdf8d));star(512,756,47,4,rgb(0xfffceb))
    star(748,647,55,4,rgb(0xffe1a0));star(260,488,42,4,rgb(0xfff9d6))
    base.lineWidth=7;rgb(0xffffff,0.23).setStroke();base.stroke()
    NSGraphicsContext.restoreGraphicsState()
    try! image.representation(using:.png,properties:[:])!.write(to:URL(fileURLWithPath:"checks/Star.iconset/"+name+".png"))
}
for n in [16,32,128,256,512]{
    render(n,"icon_\(n)x\(n)")
    render(2*n,"icon_\(n)x\(n)@2x")
}
