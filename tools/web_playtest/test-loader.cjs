// Run the real page with one tiny kit and a stand-in for Unity's filesystem.
const { chromium } = require('../../BalanceLab/node_modules/@playwright/test')
const { readFileSync } = require('node:fs')
const { createServer } = require('node:http')
const { gzipSync } = require('node:zlib')
const { join } = require('node:path')
const assert = require('node:assert/strict')

const raw = Buffer.from('Guild test kit')
const pack = gzipSync(raw)
const template = readFileSync(join(__dirname, 'index.html'), 'utf8')
  .replace('__KITS__', JSON.stringify([['Actions.bin', raw.length]]))
const server = createServer((req, res) => {
  if (req.url.endsWith('/index.html')) {
    res.setHeader('Content-Type', 'text/html')
    res.end(template)
  } else if (req.url.endsWith('/Build/Guild.loader.js')) {
    res.setHeader('Content-Type', 'text/javascript')
    res.end(`window.createUnityInstance = (_, config) => new Promise(resolve => {
      config.preRun[0]({
        FS_createPath() {}, addRunDependency() {},
        FS_createDataFile(dir, name, data) { window.mounted = [...data] },
        removeRunDependency: resolve
      })
    })`)
  } else if (req.url.endsWith('/Art/Actions.bin.pack')) {
    if (req.url.startsWith('/itch/')) res.setHeader('Content-Encoding', 'gzip')
    res.end(pack)
  } else {
    res.writeHead(404).end()
  }
})
server.listen(0, '127.0.0.1', async () => {
  let browser
  try {
    browser = await chromium.launch({channel: 'chrome', headless: true})
    const page = await browser.newPage()
    for (const mode of ['local', 'itch']) {
      await page.goto(`http://127.0.0.1:${server.address().port}/${mode}/index.html`)
      await page.locator('#cover[hidden], #cover button:not([hidden])').waitFor({state:'attached', timeout:5000})
      const message = await page.locator('#message').textContent()
      assert.ok(await page.locator('#cover').isHidden(), mode + ' ' + message)
      assert.deepEqual(await page.evaluate(() => window.mounted), [...raw])
      console.log(mode, 'PASS')
    }
  } catch (error) {
    console.error(error.message)
    process.exitCode = 1
  } finally {
    if (browser) await browser.close()
    server.close()
  }
})
