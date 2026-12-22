import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { FabHubService } from './services/fab-hub.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <header class="topbar">
      <div class="brand">
        <span class="logo">◆</span> MiniFab
        <span class="sub">Fab Monitoring</span>
      </div>
      <nav>
        <a routerLink="/" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }">Dashboard</a>
        <a routerLink="/lots" routerLinkActive="active">Lots</a>
      </nav>
      <div class="conn" [class.on]="hub.connected()">
        <span class="dot"></span>{{ hub.connected() ? 'Live' : 'Offline' }}
      </div>
    </header>
    <main><router-outlet /></main>
  `,
  styleUrl: './app.component.scss'
})
export class AppComponent {
  hub = inject(FabHubService);
}