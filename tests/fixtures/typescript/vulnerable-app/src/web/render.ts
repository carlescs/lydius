import DOMPurify from 'dompurify';

export function showGreeting(el: HTMLElement, name: string): void {
  el.innerHTML = `<h1>Hello, ${name}</h1>`;
}

export function showMessage(el: HTMLElement, message: string): void {
  el.innerHTML = message;
}

export function showSafely(el: HTMLElement, message: string): void {
  el.textContent = message;
  el.innerHTML = DOMPurify.sanitize(message);
}

export function showTrusted(el: HTMLElement, markup: string): void {
  // lydius:allow the markup comes from our own templates
  el.innerHTML = markup;
}
