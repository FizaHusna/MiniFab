import { Component, OnInit, inject, signal } from '@angular/core';
import { FabApiService } from './services/fab-api.service';
import { FabHubService } from './services/fab-hub.service';
import { Tool } from './models';

@Component({
  selector: 'app-root',
  standalone: true,
  template: `
    <h1>MiniFab connection test</h1>
    <p>
      SignalR: <b>{{ hub.connected() ? 'Connected' : 'Not connected' }}</b>
      · live updates received: <b>{{ updates() }}</b>
    </p>

    <table border="1" cellpadding="6">
      <tr><th>Tool</th><th>Step</th><th>State</th><th>Running lot</th></tr>
      @for (t of tools(); track t.id) {
        <tr>
          <td>{{ t.name }}</td>
          <td>{{ t.step }}</td>
          <td>{{ t.state }}</td>
          <td>{{ t.runningLot ?? '-' }}</td>
        </tr>
      }
    </table>
  `
})
export class AppComponent implements OnInit {
  private api = inject(FabApiService);
  hub = inject(FabHubService);

  tools = signal<Tool[]>([]);
  updates = signal(0);

  ngOnInit() {
    this.load();
    this.hub.fabChanged$.subscribe(() => {
      this.updates.update(n => n + 1);
      this.load();
    });
  }

  private load() {
    this.api.getEquipment().subscribe(t => this.tools.set(t));
  }
}