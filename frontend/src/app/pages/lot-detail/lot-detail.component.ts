import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable } from 'rxjs';
import { FabApiService } from '../../services/fab-api.service';
import { FabHubService } from '../../services/fab-hub.service';
import { LotDetail } from '../../models';

@Component({
  selector: 'app-lot-detail',
  standalone: true,
  imports: [RouterLink, DatePipe],
  templateUrl: './lot-detail.component.html',
  styleUrl: './lot-detail.component.scss'
})
export class LotDetailComponent {
  private api = inject(FabApiService);
  private hub = inject(FabHubService);
  private id = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));

  lot = signal<LotDetail | null>(null);
  error = signal<string | null>(null);
  reason = signal('');
  busy = signal(false);

  constructor() {
    this.load();
    this.hub.fabChanged$.pipe(takeUntilDestroyed()).subscribe(() => this.load());
  }

  load() {
    this.api.getLot(this.id).subscribe({
      next: l => this.lot.set(l),
      error: () => this.error.set('Lot not found')
    });
  }

  hold() {
    const reason = this.reason().trim();
    if (!reason) {
      this.error.set('Please enter a hold reason');
      return;
    }
    this.run(this.api.hold(this.id, reason), () => this.reason.set(''));
  }

  release() {
    this.run(this.api.release(this.id));
  }

  // Calls the API and shows the server's rule message if it refuses (400)
  private run(action: Observable<unknown>, onDone?: () => void) {
    this.busy.set(true);
    this.error.set(null);
    action.subscribe({
      next: () => { this.busy.set(false); onDone?.(); this.load(); },
      error: (e: HttpErrorResponse) => {
        this.busy.set(false);
        this.error.set(e.error?.error ?? 'Something went wrong');
      }
    });
  }

  label(s: string) { return s.replace(/([a-z])([A-Z])/g, '$1 $2'); }
}