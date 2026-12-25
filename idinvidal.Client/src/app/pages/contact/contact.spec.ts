import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Contact } from './contact';

describe('Contact', () => {
  async function setup() {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    const fixture = TestBed.createComponent(Contact);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const http = TestBed.inject(HttpTestingController);
    const fill = (id: string, value: string) => {
      const input = element.querySelector<HTMLInputElement>(`#${id}`)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    };
    const submit = async () => {
      element.querySelector('form')!.dispatchEvent(new Event('submit'));
      await fixture.whenStable();
    };
    return { fixture, element, http, fill, submit };
  }

  it('explains invalid fields without sending', async () => {
    const { element, http, fill, submit } = await setup();
    fill('name', '   ');
    fill('email', 'abc');
    await submit();

    http.expectNone('/api/contact');
    expect(element.querySelector('#name-error')?.textContent).toBe('請輸入姓名');
    expect(element.querySelector('#email-error')?.textContent).toBe('Email 格式不正確');
    expect(element.querySelector('#message-error')?.textContent).toBe('請輸入訊息');
  });

  it('keeps the input after a failure and confirms after success', async () => {
    const { fixture, element, http, fill, submit } = await setup();
    fill('name', '訪客');
    fill('email', 'a@example.test');
    fill('message', '您好');
    await submit();
    http.expectOne('/api/contact').flush(null, { status: 429, statusText: 'Too Many Requests' });
    await fixture.whenStable();
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('次數過多');
    expect(element.querySelector<HTMLTextAreaElement>('#message')!.value).toBe('您好');

    await submit();
    const request = http.expectOne('/api/contact');
    expect(request.request.body).toEqual({ name: '訪客', email: 'a@example.test', message: '您好', website: '' });
    request.flush(null);
    await fixture.whenStable();
    expect(element.querySelector('h1')?.textContent).toBe('訊息已送出');
    expect(element.querySelector('form')).toBeNull();
  });
});
