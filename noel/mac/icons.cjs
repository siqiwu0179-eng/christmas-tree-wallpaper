const fs=require('fs')
function block(type,bytes){
 const h=Buffer.alloc(8)
 h.write(type,'ascii')
 h.writeUInt32BE(bytes.length+8,4)
 return Buffer.concat([h,bytes])
}
const entries=[[16,'icp4','ic11'],[32,'icp5','ic12'],[128,'ic07','ic13'],[256,'ic08','ic14'],[512,'ic09','ic10']]
const icons=entries.flatMap(([size,a,b])=>[a,b].map((type,i)=>block(type,fs.readFileSync('checks/Star.iconset/icon_'+size+'x'+size+(i?'@2x':'')+'.png'))))
fs.writeFileSync('checks/Star.icns',block('icns',Buffer.concat(icons)))
