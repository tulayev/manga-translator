import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-home',
  template: `
    <h1>The same manga, in your language</h1>
    <p>Uploading and translating pages will be available here soon.</p>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Home {}
