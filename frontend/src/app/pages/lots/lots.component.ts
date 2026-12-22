import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FabApiService } from '../../services/fab-api.service';
import { FabHubService } from '../../services/fab-hub.service';
import { Lot, LotState } from '../../models';

@Component({
  selector: 'app-lots',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './lots.component.html',
  styleUrl: './lots.component.scss'
})
export class LotsComponent {
  private api = inject(FabApiService);
  private hub = inject(FabHubService);

  lots = signal<Lot[]>([]);
  search = signal('');
  stateFilter = signal<string>('');
  showCompleted = signal(false);
  states: LotState[] = ['Queued', 'Processing', 'OnHold', 'Completed'];

  // The table shows only lots that match the search and the state filter
  filtered = computed(() => {
    const q = this.search().trim().toLowerCase();
    const s = this.stateFilter();
    return this.lots().filter(l =>
      (!s || l.state === s) &&
      (!q || l.lotNumber.toLowerCase().includes(q)
          || l.product.toLowerCase().includes(q)
          || l.step.toLowerCase().includes(q)));
  });

  constructor() {
    this.load();
    this.hub.fabChanged$.pipe(takeUntilDestroyed()).subscribe(() => this.load());
  }

  load() {
    this.api.getLots(this.showCompleted()).subscribe(l => this.lots.set(l));
  }

  toggleCompleted(on: boolean) {
    this.showCompleted.set(on);
    this.load();
  }

  label(s: string) { return s.replace(/([a-z])([A-Z])/g, '$1 $2'); }
}