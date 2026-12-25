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

// 有未儲存的修改時，離開前提醒
document.querySelectorAll('form[data-warn-unsaved]').forEach((form) => {
  const snapshot = () =>
    JSON.stringify([...new FormData(form)].map(([name, value]) => [name, value instanceof File ? value.name : value]));
  // 伺服器退回的內容尚未儲存
  const rejected = form.querySelector('.validation-summary-errors, .input-validation-error') !== null;
  const saved = snapshot();
  window.addEventListener('beforeunload', (event) => {
    if (!form.dataset.busy && (rejected || snapshot() !== saved)) {
      event.preventDefault();
    }
  });
});
