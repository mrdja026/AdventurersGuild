// Run against a fresh extraction of our own web ZIP. Screenshots are for review.
const { chromium } = require('../../BalanceLab/node_modules/@playwright/test')
const fs = require('node:fs')
const http = require('node:http')
const path = require('node:path')
const assert = require('node:assert/strict')

const root = fs.realpathSync(path.resolve(__dirname, '../../Unity/Logs/WebPlaytest'))
const site = fs.realpathSync(process.argv[2] || '.')
assert.equal(path.dirname(site), root, 'Pass a fresh extraction directly under Unity/Logs/WebPlaytest')
const shots = fs.mkdtempSync(path.join(root, 'review-'))
const types = { '.html':'text/html', '.js':'text/javascript', '.wasm':'application/wasm', '.jpg':'image/jpeg' }
const server = http.createServer((req, res) => {
  const name = new URL(req.url, 'http://localhost').pathname.slice(1)
  if (name === 'host.html') {
    res.setHeader('Content-Type', 'text/html')
    return res.end(`<style>body{margin:0}iframe{border:none}</style>
      <iframe width="1120" height="720" src="http://127.0.0.1:${server.address().port}/index.html" allow="autoplay; fullscreen"></iframe>`)
  }
  if (!/^(index\.html|crest\.jpg|Build\/Guild\.(data|loader\.js|framework\.js|wasm)|Art\/\w+\.bin\.pack)$/.test(name))
    return res.writeHead(404).end()
  const file = path.join(site, name)
  if (!fs.existsSync(file) || !fs.realpathSync(file).startsWith(site + path.sep)) return res.writeHead(404).end()
  res.setHeader('Content-Type', types[path.extname(file)] || 'application/octet-stream')
  if (name.endsWith('.pack')) res.setHeader('Content-Encoding', 'gzip')
  res.setHeader('Content-Length', fs.statSync(file).size)
  fs.createReadStream(file).on('error', () => res.destroy()).pipe(res)
})

async function check(page) {
  const errors = []
  page.on('pageerror', error => errors.push(error.message))
  page.on('dialog', async dialog => { errors.push(dialog.message()); await dialog.dismiss() })
  const wait = ms => page.waitForTimeout(ms)
  const shot = async name => {
    await wait(900)
    await page.screenshot({ path:path.join(shots, name + '.jpg'), quality:90 })
  }
  async function start() {
    await page.goto(`http://localhost:${server.address().port}/host.html`)
    const frame = page.frameLocator('iframe')
    await frame.locator('#cover[hidden], #cover button:not([hidden])').waitFor({state:'attached', timeout:150000})
    if (await frame.locator('#cover button').isVisible()) throw Error(await frame.locator('#message').textContent())
    await wait(4400)
  }
  async function click(x,y) {
    await page.mouse.click(x, y, {delay:200})
    await wait(700)
  }
  // Unity draws its menus on a canvas. Coordinates target the fixed desktop viewport.
  await start()
  await shot('title')
  await click(793,343) // New game
  await shot('yard')
  await click(952,616) // Quest board
  await shot('quest')
  await click(895,584) // Seal for dawn
  await click(953,54)  // Next block
  await click(361,582) // Watch
  await shot('field')
  const game = page.frames().find(f => f.url().endsWith('/index.html'))
  await game.waitForFunction(async () => {
    const info = (await indexedDB.databases()).find(db => db.name.includes('idbfs'))
    if (!info) return false
    const db = await new Promise((resolve, reject) => {
      const open = indexedDB.open(info.name)
      open.onsuccess = () => resolve(open.result)
      open.onerror = () => reject(open.error)
    })
    try {
      for (const store of db.objectStoreNames) {
        const keys = await new Promise((resolve, reject) => {
          const request = db.transaction(store).objectStore(store).getAllKeys()
          request.onsuccess = () => resolve(request.result)
          request.onerror = () => reject(request.error)
        })
        if (keys.some(key => String(key).endsWith('/campaign.guild'))) return true
      }
      return false
    } finally { db.close() }
  }, undefined, {polling:500, timeout:10000})
  await start()
  await shot('reload')
  await click(795,276) // Continue
  await shot('continued')
  await click(952,616) // Watch party
  await click(995,42)  // 1x
  await wait(4800)
  await shot('combat')
  assert.deepEqual(errors, [])
  console.log('Startup, campaign storage and reload passed. Inspect the screenshots for party continuity and combat.')
}

server.listen(0, '127.0.0.1', async () => {
  let browser
  console.log('Screenshots:', shots)
  try {
    browser = await chromium.launch({channel:'chrome', headless:true})
    await check(await browser.newPage({viewport:{width:1120,height:720}}))
  } catch (error) {
    console.error(error.message)
    process.exitCode = 1
  } finally {
    server.close()
    if (browser) await browser.close()
  }
})
