const operators = {
  'Clustered Index Scan': '依序讀取資料表', 'Clustered Index Seek': '用主鍵直接定位', 'Index Scan': '依序讀取索引',
  'Index Seek': '用索引直接定位', 'Sort': '排序', 'Parallelism': '合併平行執行的結果', 'Top': '取前幾筆',
  'Stream Aggregate': '統計', 'Hash Match': '雜湊統計', 'Compute Scalar': '計算欄位', 'Clustered Index Insert': '寫入資料表',
  'Index Insert': '寫入索引', 'Table Spool': '暫存資料', 'Sequence': '依序執行', 'Split': '分送異動', 'Filter': '篩選',
};
const $ = id => document.getElementById(id);
const number = value => value.toLocaleString('zh-TW');
const time = ms => ms < 1 ? '不到 1 ms' : `${number(Math.round(ms))} ms`;

function element(tag, properties = {}, ...children) {
  const node = Object.assign(document.createElement(tag), properties);
  node.append(...children);
  return node;
}

async function request(url, method = 'GET') {
  const response = await fetch(url, { method, headers: method === 'POST' ? { 'X-Lab': '1' } : {} });
  const body = await response.json().catch(() => null);
  if (!response.ok) throw new Error(body?.detail ?? `執行失敗（${response.status}）`);
  return body;
}

function chart(title, experiment, result, pick, format) {
  const max = Math.max(pick(result.before), pick(result.after));
  const bar = (name, label) => {
    const value = pick(result[name]);
    const fill = element('span', { className: 'fill' });
    fill.style.width = `${value / max * 65}%`;
    return element('div', { className: `bar ${name}`, title: `各次時間：${result[name].samplesMs.map(x => x.toFixed(1)).join('、')} ms` },
      element('span', { textContent: label }), element('span', { className: 'track' }, fill, format(value)));
  };
  return element('div', {}, element('h3', { textContent: title }), bar('before', experiment.before.label), bar('after', experiment.after.label));
}

function variant(name, experiment, result) {
  const source = experiment[name];
  const node = element('div', {},
    element('h3', {}, element('span', { className: `key ${name}` }), source.label),
    element('pre', { textContent: (source.prepare ? `${source.prepare}\n\n` : '') + source.sql }));
  if (result) {
    node.append(element('h3', { textContent: '實際執行計畫' }), element('ul', { className: 'plan' }, ...result[name].plan.map(step => {
      const rows = step.rowsRead ? `讀過 ${number(step.rowsRead)} 筆，留下 ${number(step.rows)} 筆` : step.rows === null ? null : `${number(step.rows)} 筆`;
      const item = element('li', {}, operators[step.operator] ?? step.operator,
        element('small', { textContent: [step.operator, step.target, rows].filter(Boolean).join(' · ') }));
      item.style.setProperty('--depth', step.depth);
      return item;
    })));
  }
  return node;
}

function render(experiment, result) {
  const button = element('button', { textContent: result ? '重新執行' : '執行', onclick: () => work(() => run(experiment)) });
  const section = element('section', { id: experiment.id },
    element('div', { className: 'heading' }, element('h2', { textContent: experiment.title }), button));
  if (result) {
    section.append(element('p', { className: 'summary',
      textContent: `邏輯讀取由 ${number(result.before.logicalReads)} 頁變為 ${number(result.after.logicalReads)} 頁，時間由 ${time(result.before.medianMs)} 變為 ${time(result.after.medianMs)}`.replace('變為 不到', '變為不到') }));
  }
  section.append(element('dl', {}, ...[['問題', 'problem'], ['原因', 'cause'], ['做法', 'action'], ['取捨', 'tradeoff']]
    .flatMap(([label, key]) => [element('dt', { textContent: label }), element('dd', { textContent: experiment[key] })])));
  if (result) {
    section.append(
      element('div', { className: 'pair' },
        chart('邏輯讀取（頁）', experiment, result, x => x.logicalReads, number),
        chart('執行時間（中位數）', experiment, result, x => x.medianMs, time)),
      element('p', { className: 'muted', textContent:
        `${result.sameResult ? '兩種寫法的結果一致' : '注意：兩種寫法的結果不同'}，各 ${number(result.before.rows)} 筆。量測時間 ${new Date(result.measuredAt).toLocaleString('zh-TW')}` }));
  }
  section.append(element('div', { className: 'pair' }, variant('before', experiment, result), variant('after', experiment, result)));
  const old = $(experiment.id);
  old ? old.replaceWith(section) : $('experiments').append(section);
}

function showStatus(status) {
  $('environment').textContent = `環境：${status.version}，${status.cpu}`;
  $('create').hidden = status.exists;
  $('run-all').hidden = !status.ready;
  $('delete').hidden = !status.exists;
  if (status.exists && !status.ready) $('message').textContent = '實驗資料不完整，請先刪除實驗資料庫再重新建立。';
  ready = status.ready;
}

let ready = false;
let experiments = [];

async function run(experiment) {
  $('message').textContent = `正在執行：${experiment.title}`;
  render(experiment, await request(`/api/experiments/${experiment.id}/run`, 'POST'));
}

// 執行期間停用所有按鈕，結束後才恢復
async function work(action, done = '執行完成') {
  document.querySelectorAll('button').forEach(x => x.disabled = true);
  try {
    await action();
    $('message').textContent = done;
  } catch (error) {
    $('message').textContent = error.message;
  }
  updateButtons();
}

function updateButtons() {
  document.querySelectorAll('header button').forEach(x => x.disabled = false);
  document.querySelectorAll('section button').forEach(x => x.disabled = !ready);
}

$('create').onclick = () => work(async () => {
  $('message').textContent = '正在建立 100 萬筆資料，約需半分鐘';
  showStatus(await request('/api/database/create', 'POST'));
}, '實驗資料已建立');
$('delete').onclick = () => confirm('刪除實驗資料庫？量測結果會保留。') && work(async () =>
  showStatus(await request('/api/database/delete', 'POST')), '實驗資料庫已刪除');
$('run-all').onclick = () => work(async () => { for (const experiment of experiments) await run(experiment); });

(async () => {
  let results;
  [experiments, results] = await Promise.all([request('/api/experiments'), request('/api/results')]);
  experiments.forEach(x => render(x, results[x.id]));
  try {
    showStatus(await request('/api/status'));
  } catch (error) {
    $('message').textContent = error.message;
  }
  updateButtons();
})();
