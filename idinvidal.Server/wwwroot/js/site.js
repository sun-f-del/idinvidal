// 送出表單：需要時先確認，再顯示處理中並防止重複送出
document.addEventListener('submit', (event) => {
  const form = event.target;
  // 欄位驗證未通過時已被取消
  if (event.defaultPrevented) {
    return;
  }
  if (form.dataset.busy) {
    event.preventDefault();
    return;
  }
  if (form.dataset.confirm && !window.confirm(form.dataset.confirm)) {
    event.preventDefault();
    return;
  }

  const button = event.submitter ?? form.querySelector('button:not([type="button"])');
  const hasFile = [...form.querySelectorAll('input[type="file"]')].some((input) => input.files.length);
  const text = hasFile ? '上傳中…' : (button?.dataset.busyText ?? '處理中…');
  if (form.hasAttribute('data-download')) {
    event.preventDefault();
    downloadFile(form, button, text);
  } else {
    setBusy(form, button, text);
  }
});

// 按上一頁返回時，瀏覽器可能還原成處理中的畫面
window.addEventListener('pageshow', (event) => {
  if (event.persisted) {
    document.querySelectorAll('form[data-busy]').forEach((form) => clearBusy(form));
  }
});

function setBusy(form, button, text) {
  form.dataset.busy = 'true';
  if (!button) {
    return;
  }
  const spinner = document.createElement('span');
  spinner.className = 'spinner-border spinner-border-sm me-2';
  spinner.setAttribute('aria-hidden', 'true');
  button.dataset.label = button.textContent;
  button.setAttribute('aria-disabled', 'true');
  button.replaceChildren(spinner, text);
}

function clearBusy(form) {
  delete form.dataset.busy;
  form.querySelectorAll('button[data-label]').forEach((button) => {
    button.textContent = button.dataset.label;
    button.removeAttribute('aria-disabled');
    delete button.dataset.label;
  });
}

// 下載檔案不會換頁，因此自行取得檔案，才知道何時完成
async function downloadFile(form, button, text) {
  const message = form.querySelector('[data-download-error]');
  message.textContent = '';
  setBusy(form, button, text);
  try {
    const response = await fetch(`${form.action}?${new URLSearchParams(new FormData(form))}`);
    if (response.redirected && /\/account\//i.test(response.url)) {
      window.location.reload(); // 登入已逾時
      return;
    }
    if (!response.ok || !response.headers.get('Content-Type')?.startsWith('application/pdf')) {
      message.textContent = response.ok ? errorIn(await response.text()) : '下載失敗，請再按一次重試。';
      return;
    }
    const name = /filename\*=UTF-8''([^;]+)/i.exec(response.headers.get('Content-Disposition') ?? '')?.[1];
    const link = document.createElement('a');
    link.href = URL.createObjectURL(await response.blob());
    link.download = name ? decodeURIComponent(name) : '履歷.pdf';
    link.click();
    setTimeout(() => URL.revokeObjectURL(link.href), 60000);
  } catch {
    message.textContent = '下載失敗，請再按一次重試。';
  } finally {
    clearBusy(form);
  }
}

// 伺服器以頁面回應時，取出其中的錯誤訊息
function errorIn(html) {
  const page = new DOMParser().parseFromString(html, 'text/html');
  const texts = [...page.querySelectorAll('.alert-danger, .field-validation-error, .validation-summary-errors li')]
    .map((x) => x.textContent.trim())
    .filter(Boolean);
  return [...new Set(texts)].join('；') || '下載失敗，請再按一次重試。';
}

// 很長的文字先顯示約 6 行，按下按鈕再展開
document.querySelectorAll('[data-long-text]').forEach((box, index) => {
  const content = box.firstElementChild;
  const clip = document.createElement('div');
  clip.className = 'clip';
  clip.id = `long-text-${index}`;
  content.replaceWith(clip);
  clip.append(content);

  const button = document.createElement('button');
  button.type = 'button';
  button.className = 'btn btn-outline-primary mt-2';
  button.setAttribute('aria-controls', clip.id);
  button.hidden = true;
  box.append(button);

  let expanded = false;
  const render = () => {
    // 只多出一兩行時直接全部顯示
    const long = content.offsetHeight > parseFloat(getComputedStyle(content).lineHeight) * 8 + 1;
    box.classList.toggle('long', long);
    clip.classList.toggle('collapsed', long && !expanded);
    button.hidden = !long;
    button.textContent = expanded ? '收合' : '展開全文';
    button.setAttribute('aria-expanded', String(expanded));
  };
  button.addEventListener('click', () => {
    expanded = !expanded;
    render();
    if (!expanded && box.getBoundingClientRect().top < 0) {
      box.scrollIntoView();
    }
  });
  new ResizeObserver(render).observe(content);
});

// 顯示目前字數。換行送出後是兩個字元，與伺服器的計算方式一致
document.querySelectorAll('[data-val-length-max], [data-line-max]').forEach((field) => {
  const lineMax = Number(field.dataset.lineMax);
  const max = lineMax || Number(field.dataset.valLengthMax);
  const count = document.createElement('div');
  count.className = 'form-text';
  count.id = `${field.id}-count`;
  field.after(count);
  field.setAttribute('aria-describedby', `${field.getAttribute('aria-describedby') ?? ''} ${count.id}`.trim());

  const render = () => {
    const lines = field.value.split('\n').map((line) => line.trim()).filter(Boolean);
    const length = lineMax
      ? Math.max(0, ...lines.map((line) => line.length))
      : field.value.length + field.value.split('\n').length - 1;
    const over = length > max ? `，超過 ${length - max} 字` : '';
    count.textContent = (lineMax ? `${lines.length} 項，最長一項 ` : '') + `${length} / ${max} 字${over}`;
    count.classList.toggle('text-danger', length > max);
    // 單行欄位通常很短，接近上限才提示
    count.hidden = field.tagName === 'INPUT' && length < max * 0.8;
  };
  field.addEventListener('input', render);
  render();
});

// 表單目前的內容。Draft 開頭的欄位由自動儲存維護，不算使用者的修改
function snapshotOf(form, includeFiles = true) {
  return JSON.stringify(
    [...new FormData(form)]
      .filter(([name]) => !name.startsWith('Draft'))
      .map(([name, value]) => [name, value instanceof File ? (includeFiles ? value.name : '') : value]),
  );
}

// 有未儲存的修改時，離開前提醒
const savedSnapshots = new WeakMap();
document.querySelectorAll('form[data-warn-unsaved]').forEach((form) => {
  // 伺服器退回的內容尚未儲存
  const rejected = form.querySelector('.validation-summary-errors, .input-validation-error') !== null;
  savedSnapshots.set(form, rejected ? null : snapshotOf(form));
  window.addEventListener('beforeunload', (event) => {
    if (!form.dataset.busy && snapshotOf(form) !== savedSnapshots.get(form)) {
      event.preventDefault();
    }
  });
  if (form.dataset.draftUrl) {
    autosave(form);
  }
});

/*
 * 自動儲存草稿。表單需要：
 * - data-draft-url：以 POST 接收整份表單（不含檔案），成功時回傳 JSON { draftId, draftVersion }；
 *   草稿已在別處修改或已發布時回傳 409，且不可重新建立草稿。
 * - 隱藏欄位 DraftId、DraftVersion，以及顯示狀態的 [data-draft-status]。
 */
function autosave(form) {
  const status = form.querySelector('[data-draft-status]');
  let timer = null;
  let request = null;
  let stopped = false;

  const isSaved = () => snapshotOf(form, false) === savedSnapshots.get(form);
  const schedule = (delay) => {
    if (!stopped) {
      timer ??= setTimeout(save, delay);
    }
  };
  const show = (text, failed = false) => {
    // 只有失敗時由報讀器主動讀出，避免打字時一直被打斷
    status.toggleAttribute('role', false);
    if (failed) {
      status.setAttribute('role', 'alert');
    }
    status.classList.toggle('text-danger', failed);
    status.textContent = text;
  };

  async function save() {
    clearTimeout(timer);
    timer = null;
    if (stopped || request || form.dataset.busy || isSaved()) {
      return;
    }
    const snapshot = snapshotOf(form, false);
    const body = new FormData(form);
    form.querySelectorAll('input[type="file"]').forEach((input) => body.delete(input.name));
    request = new AbortController();
    show('草稿儲存中…');
    let failure = '';
    try {
      const response = await fetch(form.dataset.draftUrl, { method: 'POST', body, signal: request.signal });
      if (response.status === 409) {
        stopped = true;
        failure = '這份內容已在其他視窗修改，已停止自動儲存。請先複製你的修改，再重新開啟此頁。';
      } else if (response.redirected && /\/account\//i.test(response.url)) {
        failure = '登入已逾時，草稿尚未儲存。請在新分頁登入，這裡會自動再試一次。';
      } else if (!response.ok) {
        throw new Error();
      } else {
        const result = await response.json();
        form.elements.DraftId.value = result.draftId;
        form.elements.DraftVersion.value = result.draftVersion;
        savedSnapshots.set(form, snapshot);
      }
    } catch {
      failure = '草稿尚未儲存，稍後會自動再試一次。';
    }
    request = null;
    if (form.dataset.busy) {
      return; // 已送出表單
    }
    if (failure) {
      show(failure, true);
      schedule(30000);
      return;
    }
    const time = new Date().toLocaleTimeString('zh-TW', { hour: '2-digit', minute: '2-digit', hour12: false });
    show(`草稿已儲存（${time}）`);
    if (!isSaved()) {
      schedule(3000); // 儲存期間又有修改
    }
  }

  // 從第一個修改起算 3 秒，持續打字時也會定期儲存
  form.addEventListener('input', () => schedule(3000));
  if (!isSaved()) {
    schedule(3000); // 伺服器退回的內容
  }
  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'hidden') {
      save();
    }
  });
  // 正式送出後，草稿不可再寫入
  form.addEventListener('submit', () => setTimeout(() => form.dataset.busy && request?.abort()));
}
