// 正式建置：從 API 取得內容寫入 HTML，並確認每一頁都有內容。
// 用法：PRERENDER_API_URL 為可連線的後端，SITE_URL 為正式網址。
import { execSync } from 'node:child_process';
import { readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

const fail = (message) => {
  console.error(`建置失敗：${message}`);
  process.exit(1);
};

const env = { ...process.env };
for (const name of ['PRERENDER_API_URL', 'SITE_URL']) {
  if (!/^https?:\/\/[^/]+$/.test(env[name] ?? '')) {
    fail(`請設定環境變數 ${name}，例如 https://example.com（結尾不含斜線）`);
  }
}

const profile = await fetch(`${env.PRERENDER_API_URL}/api/profile`).catch(() => null);
if (!profile) {
  fail(`無法連線到 ${env.PRERENDER_API_URL}，請確認後端已啟動`);
}
if (!profile.ok) {
  fail(`讀取個人資料失敗（HTTP ${profile.status}），請先在後台填寫個人資料`);
}

execSync('npx ng build', { stdio: 'inherit', env });

const output = 'dist/idinvidal-client/browser';
const pages = readdirSync(output, { recursive: true })
  .map(String)
  // index.csr.html 是供建置後新增的專案使用的空白頁
  .filter((file) => file.endsWith('.html') && file !== 'index.csr.html');
const incomplete = pages.filter((file) =>
  readFileSync(join(output, file), 'utf8').includes('data-load-status'),
);
if (incomplete.length) {
  fail(`以下頁面沒有內容：${incomplete.join('、')}`);
}
// 後台內容異動後，伺服器改送 index.csr.html。社群網站不執行 JavaScript，因此先寫入分享圖
const emptyPage = join(output, 'index.csr.html');
const html = readFileSync(emptyPage, 'utf8');
const withImage = html.replace(
  '</head>',
  `<meta property="og:image" content="${env.SITE_URL}/og-image.png"><meta name="twitter:card" content="summary_large_image"></head>`,
);
if (withImage === html) {
  fail('無法在 index.csr.html 加入分享圖');
}
writeFileSync(emptyPage, withImage);

console.log(`完成，共 ${pages.length} 頁都含有內容。`);
