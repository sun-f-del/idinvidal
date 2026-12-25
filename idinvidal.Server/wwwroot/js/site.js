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
