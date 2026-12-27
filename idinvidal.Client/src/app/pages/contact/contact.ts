import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, afterNextRender, inject, signal, viewChild } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { ContentService } from '../../core/content.service';
import { SeoService } from '../../core/seo.service';

type FieldName = 'name' | 'email' | 'message';

@Component({
  selector: 'app-contact',
  imports: [ReactiveFormsModule],
  templateUrl: './contact.html',
  styleUrl: './contact.scss',
})
export class Contact {
  private readonly content = inject(ContentService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly doneHeading = viewChild<ElementRef<HTMLElement>>('done');

  // 長度限制與後端 ContactRequest 相同
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(254)]],
    message: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(4000)]],
    website: '',
  });

  /** 程式載入完成前不可送出，否則瀏覽器會把內容放進網址。 */
  protected readonly ready = signal(false);
  protected readonly sending = signal(false);
  protected readonly sent = signal(false);
  protected readonly submitted = signal(false);
  protected readonly error = signal('');

  constructor() {
    inject(SeoService).setPage({
      title: '聯絡我',
      description: '透過表單留下訊息與聯絡方式。',
      path: '/contact',
    });
    afterNextRender(() => this.ready.set(true));
  }

  protected errorOf(name: FieldName): string {
    // name 的型別是封閉的 FieldName 聯集，不是外部輸入，以下索引不是真正的物件注入風險
    // eslint-disable-next-line security/detect-object-injection
    const control = this.form.controls[name];
    if (control.valid || !(control.touched || this.submitted())) {
      return '';
    }
    if (control.hasError('maxlength')) {
      return `最多 ${control.getError('maxlength').requiredLength} 個字`;
    }
    return control.hasError('email') ? 'Email 格式不正確'
      // eslint-disable-next-line security/detect-object-injection
      : { name: '請輸入姓名', email: '請輸入 Email', message: '請輸入訊息' }[name];
  }

  protected submit(): void {
    if (this.sending()) {
      return;
    }
    this.submitted.set(true);
    this.error.set('');
    if (this.form.invalid) {
      this.focusFirstInvalid();
      return;
    }

    this.sending.set(true);
    this.content
      .sendMessage(this.form.getRawValue())
      .pipe(finalize(() => this.sending.set(false)))
      .subscribe({
        next: () => {
          this.sent.set(true);
          // 表單已移除，把焦點移到完成訊息
          setTimeout(() => this.doneHeading()?.nativeElement.focus());
        },
        error: (error: unknown) => this.error.set(messageOf(error)),
      });
  }

  private focusFirstInvalid(): void {
    // n 的型別是封閉的 FieldName 聯集，不是外部輸入，以下索引不是真正的物件注入風險
    // eslint-disable-next-line security/detect-object-injection
    const name = (['name', 'email', 'message'] as const).find((n) => this.form.controls[n].invalid);
    this.host.nativeElement.querySelector<HTMLElement>(`#${name}`)?.focus();
  }
}

function messageOf(error: unknown): string {
  const status = error instanceof HttpErrorResponse ? error.status : 0;
  if (status === 429) {
    return '傳送次數過多，請 10 分鐘後再試。';
  }
  if (status === 400) {
    return '內容不符合格式，請檢查姓名、Email 與訊息。';
  }
  return '傳送失敗，內容仍保留在表單中，請稍後再試。';
}
