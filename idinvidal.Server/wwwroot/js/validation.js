// 後台表單的輸入檢查。在 jquery.validate 與 unobtrusive 之後載入
(() => {
  const $ = window.jQuery;

  // 沒有自訂訊息時，套件預設顯示英文
  $.extend($.validator.messages, {
    required: '請輸入內容',
    number: '請輸入數字',
    step: '請輸入整數',
    email: 'Email 格式不正確',
    dateISO: '日期沒有填完整或不存在。請補齊年月日，或全部清除',
  });

  // 日期只填一部分時，瀏覽器回報的值是空字串，必須另外檢查，否則會被當成沒有填寫
  const dateISO = $.validator.methods.dateISO;
  $.validator.methods.dateISO = function (value, element) {
    return !element.validity.badInput && dateISO.call(this, value, element);
  };

  // 送出前檢查檔案大小。超過伺服器上限時連線會直接中斷，無法顯示訊息
  $.validator.addMethod('filesize', (value, element, max) =>
    [...element.files].every((file) => file.size <= Number(max)));
  $.validator.unobtrusive.adapters.addSingleVal('filesize', 'max');

  document.querySelectorAll('form[data-warn-unsaved]').forEach((form) => {
    form.addEventListener('change', ({ target }) => {
      if (target.type === 'file') {
        $(target).valid();
        return;
      }
      if (!target.matches('textarea, input[type="text"], input[type="tel"]')) {
        return;
      }
      // 與伺服器相同：去除前後空白，網址代稱轉小寫
      const trimmed = target.value.trim();
      const value = 'lowercase' in target.dataset ? trimmed.toLowerCase() : trimmed;
      if (target.value !== value) {
        target.value = value;
        target.dispatchEvent(new Event('input', { bubbles: true }));
      }
    });
  });

  // 填寫技能說明時自動勾選該技能
  document.querySelectorAll('[data-checks]').forEach((note) => {
    note.addEventListener('input', () => {
      if (note.value.trim()) {
        document.getElementById(note.dataset.checks).checked = true;
      }
    });
  });

  // 伺服器退回時，移到第一個錯誤欄位。有整份表單的錯誤時留在頂端，先看到該訊息
  const invalid = document.querySelectorAll('.input-validation-error');
  invalid.forEach((field) => field.setAttribute('aria-invalid', 'true'));
  if (invalid.length && !document.querySelector('.validation-summary-errors')) {
    invalid[0].focus({ preventScroll: true });
    invalid[0].scrollIntoView({ block: 'center' });
  }
})();
