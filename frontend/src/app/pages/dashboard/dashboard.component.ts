import { Component, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FabApiService } from '../../services/fab-api.service';
import { FabHubService } from '../../services/fab-hub.service';
import { Summary, Tool, WipRow } from '../../models';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [DatePipe],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss'
})
export class DashboardComponent {
  private api = inject(FabApiService);
  private hub = inject(FabHubService);

  summary = signal<Summary | null>(null);
  wip = signal<WipRow[]>([]);
  tools = signal<Tool[]>([]);
  lastUpdate = signal<Date | null>(null);

  // Biggest WIP total: used to scale the bars
  maxWip = computed(() =>
    Math.max(1, ...this.wip().map(r => r.queued + r.processing + r.onHold)));

  // Tools grouped by process step, in route order
  toolGroups = computed(() => {
    const groups: { step: string; tools: Tool[] }[] = [];
    for (const t of this.tools()) {
      let g = groups.find(x => x.step === t.step);
      if (!g) { g = { step: t.step, tools: [] }; groups.push(g); }
      g.tools.push(t);
    }
    return groups;
  });

  constructor() {
    this.load();
    // Reload whenever the server says something changed
    this.hub.fabChanged$.pipe(takeUntilDestroyed()).subscribe(() => this.load());
  }

  private load() {
    this.api.getSummary().subscribe(s => this.summary.set(s));
    this.api.getWip().subscribe(w => this.wip.set(w));
    this.api.getEquipment().subscribe(t => {
      this.tools.set(t);
      this.lastUpdate.set(new Date());
    });
  }

  pct(n: number) { return (n / this.maxWip()) * 100; }

  // "UnscheduledDown" → "Unscheduled Down"
  label(state: string) { return state.replace(/([a-z])([A-Z])/g, '$1 $2'); }

  // How long a tool has been in its current state
  since(iso: string) {
    const s = Math.max(0, Math.floor((Date.now() - new Date(iso).getTime()) / 1000));
    return s < 60 ? `${s}s` : `${Math.floor(s / 60)}m`;
  }
}