import { exec, execFile } from 'node:child_process';

export class Tools {
  ping(host: string): void {
    exec(`ping -c 1 ${host}`);
  }

  // Safe: no shell, and the value is its own argument.
  pingSafely(host: string): void {
    execFile('ping', ['-c', '1', host]);
  }

  status(): void {
    exec('git status');
  }
}
