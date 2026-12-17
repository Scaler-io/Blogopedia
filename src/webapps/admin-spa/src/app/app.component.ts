import { Component, signal } from '@angular/core';

@Component({
  selector: 'admin-root',
  standalone: false,
  styleUrl: './app.component.scss',
  templateUrl: './app.component.html',
})
export class App {
  protected readonly title = signal('admin-spa');
}
