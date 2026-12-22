import { Routes } from '@angular/router';
import { DashboardComponent } from './pages/dashboard/dashboard.component';
import { LotsComponent } from './pages/lots/lots.component';
import { LotDetailComponent } from './pages/lot-detail/lot-detail.component';

export const routes: Routes = [
  { path: '', component: DashboardComponent },
  { path: 'lots', component: LotsComponent },
  { path: 'lots/:id', component: LotDetailComponent },
];