// Use the approved standalone HTML as input. Changes are private to the app.
const fs=require('fs')
const source=fs.readFileSync('../../星愿圣诞树.html','utf8')
function replaceOnce(src,needle,repl){
 if(!src.includes(needle))throw Error('Missing hook '+needle)
 return src.replace(needle,()=>repl)
}
let html=replaceOnce(source,'let prev=0\nfunction frame(now){',`
let paused=false,scheduled=false,lastTick=0,counter=0
const tell=message=>window.webkit.messageHandlers.noel.postMessage(message)
function requestNext(){
 if(!paused && !scheduled){scheduled=true;requestAnimationFrame(frame)}
}
function setPaused(value){
 paused=value
 document.documentElement.classList.toggle('stopped',value)
 prev=0
 if(!paused){lastTick=0;requestNext()}
}
function clickAt(x,y){
 trail({clientX:x,clientY:y},true)
 change(1)
}
let prev=0
function frame(now){
 scheduled=false
 if(paused)return
 if(prev && now-lastTick<31){requestNext();return}
 lastTick=now
 counter++
`)
html=replaceOnce(html,'requestAnimationFrame(frame)\n}\nasync function init','requestNext()\n}\nasync function init')
html=replaceOnce(html,'frame(performance.now());loading.style.opacity=\'0\'',`frame(performance.now());loading.style.opacity='0';tell('ready')`)
html=replaceOnce(html,'console.error(e);loading.textContent=e.message','tell("error "+String(e));loading.textContent=e.message')
html=replaceOnce(html,'</style>', '.stopped .line.live:after{animation-play-state:paused}</style>')
html=replaceOnce(html,'<meta charset="utf-8">',`<meta charset="utf-8"><meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src data:; style-src 'unsafe-inline'; script-src 'unsafe-inline'">`)
html=replaceOnce(html,"'use strict';",`'use strict';
window.addEventListener('error',e=>window.webkit.messageHandlers.noel.postMessage('error '+e.message));`)
html=replaceOnce(html,"words.textContent=lastLine=wishes[dest]","tell('form '+dest);words.textContent=lastLine=wishes[dest]")
fs.writeFileSync(process.argv[2],html)
