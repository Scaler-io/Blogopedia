import { Component, signal } from '@angular/core';

@Component({
  selector: 'user-root',
  standalone: false,
  styleUrl: './app.component.scss',
  templateUrl: './app.component.html',
})
export class App {
  protected readonly title = signal('user-spa');
}
