import { HttpErrorResponse } from '@angular/common/http';
import { passkeyErrorMessage } from './webauthn.service';

describe('passkeyErrorMessage', () => {
  it('explains a refused domain', () => {
    const message = passkeyErrorMessage(
      new DOMException('This is an invalid domain.', 'SecurityError'),
      'Could not add the passkey.',
    );

    expect(message).toContain('This is an invalid domain.');
    expect(message).toContain("dashboard's own host name");
  });

  it('recognizes a passkey the device already holds', () => {
    expect(
      passkeyErrorMessage(new DOMException('', 'InvalidStateError'), 'Could not add the passkey.'),
    ).toContain('already holds a passkey');
  });

  it('passes on other browser errors with their name', () => {
    expect(
      passkeyErrorMessage(new DOMException('Odd.', 'UnknownError'), 'Could not add the passkey.'),
    ).toBe('Could not add the passkey. The browser said: UnknownError: Odd.');
  });

  it('uses the API problem detail, and names the status of a bare server error', () => {
    const refused = new HttpErrorResponse({
      status: 400,
      error: { detail: 'The passkey could not be verified. Try again.' },
    });
    const failed = new HttpErrorResponse({ status: 500, error: { title: 'Error' } });

    expect(passkeyErrorMessage(refused, 'x')).toBe('The passkey could not be verified. Try again.');
    expect(passkeyErrorMessage(failed, 'Could not add the passkey.')).toBe(
      'Could not add the passkey. The server answered 500; its log says why.',
    );
  });
});
