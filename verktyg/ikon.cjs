// Ritar Overglass programikon (SVG → PNG i flera storlekar → .ico med PNG-poster).
// Kräver playwright-core + Chrome:  node verktyg/ikon.cjs [sökväg till playwright-core]
const fs = require("fs"), path = require("path");
const pw = process.argv[2] || path.join(__dirname, "..", "..", "verktyg", "testsidor", "node_modules", "playwright-core");
const { chromium } = require(pw);
const ut = path.join(__dirname, "..", "resurser");

const svg = (s) => `<svg xmlns="http://www.w3.org/2000/svg" width="${s}" height="${s}" viewBox="0 0 256 256">
  <defs>
    <linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#211a44"/><stop offset="1" stop-color="#0c0a19"/></linearGradient>
    <linearGradient id="glas" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#8b7cf6" stop-opacity=".92"/><stop offset="1" stop-color="#5ee0f0" stop-opacity=".78"/></linearGradient>
  </defs>
  <rect x="8" y="8" width="240" height="240" rx="56" fill="url(#g)"/>
  <rect x="8.5" y="8.5" width="239" height="239" rx="55.5" fill="none" stroke="#3a3168" stroke-width="3"/>
  <rect x="40" y="52" width="140" height="104" rx="${s >= 48 ? 14 : 18}" fill="none" stroke="#6d66a6" stroke-width="${s >= 48 ? 10 : 16}"/>
  <rect x="86" y="104" width="134" height="100" rx="${s >= 48 ? 16 : 20}" fill="url(#glas)"/>
  ${s >= 48 ? `<rect x="86" y="104" width="134" height="100" rx="16" fill="none" stroke="#ffffff" stroke-opacity=".55" stroke-width="3"/>` : ""}
  <path d="M138 132 L138 176 L174 154 Z" fill="#ffffff"/>
</svg>`;

(async () => {
  const browser = await chromium.launch({ executablePath: "C:/Program Files/Google/Chrome/Application/chrome.exe", headless: true });
  const page = await browser.newPage({ viewport: { width: 400, height: 400 } });
  const storlekar = [16, 24, 32, 48, 64, 128, 256];
  const pngar = [];
  for (const s of storlekar) {
    await page.setContent(`<html><body style="margin:0;background:transparent">${svg(s)}</body></html>`);
    pngar.push(await page.locator("svg").screenshot({ omitBackground: true, animations: "disabled", caret: "initial", timeout: 10000 }));
  }
  await browser.close();
  fs.writeFileSync(path.join(ut, "ikon.png"), pngar[storlekar.indexOf(256)]);
  // ICO: 6 byte huvud + 16 byte per post, sedan PNG-data.
  const huvud = Buffer.alloc(6); huvud.writeUInt16LE(0, 0); huvud.writeUInt16LE(1, 2); huvud.writeUInt16LE(storlekar.length, 4);
  const poster = []; let offset = 6 + 16 * storlekar.length;
  storlekar.forEach((s, i) => {
    const p = Buffer.alloc(16);
    p.writeUInt8(s >= 256 ? 0 : s, 0); p.writeUInt8(s >= 256 ? 0 : s, 1); p.writeUInt8(0, 2); p.writeUInt8(0, 3);
    p.writeUInt16LE(1, 4); p.writeUInt16LE(32, 6); p.writeUInt32LE(pngar[i].length, 8); p.writeUInt32LE(offset, 12);
    offset += pngar[i].length; poster.push(p);
  });
  fs.writeFileSync(path.join(ut, "overglass.ico"), Buffer.concat([huvud, ...poster, ...pngar]));
  console.log("klart: resurser/ikon.png, resurser/overglass.ico");
})();
