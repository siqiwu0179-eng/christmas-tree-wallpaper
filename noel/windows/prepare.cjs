// Keep one particle scene and the same pause/click bridge for both platforms.
const fs = require('node:fs')
const path = require('node:path')
const {execFileSync} = require('node:child_process')
const output = path.join(__dirname, 'Scene.html')
execFileSync(process.execPath, ['package.cjs', output], {cwd: path.join(__dirname, '..', 'mac')})
const mac = fs.readFileSync(output, 'utf8')
const scene = mac.replaceAll('window.webkit.messageHandlers.noel.postMessage', 'window.chrome.webview.postMessage')
  .replace("'Songti SC',STSong", "'Songti SC',STSong,'SimSun'")
if (scene.includes('window.webkit.') || !scene.includes('window.chrome.webview.postMessage') ||
    Buffer.byteLength(scene) > 1900000) throw Error('WebView2 scene needs review')
fs.writeFileSync(output, scene)
