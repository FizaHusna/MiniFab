import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { E10State, Lot, LotDetail, Summary, Tool, WipRow } from '../models';

const API = 'http://localhost:5070/api';

@Injectable({ providedIn: 'root' })
export class FabApiService {
  private http = inject(HttpClient);

  getLots(includeCompleted = false) {return this.http.get<Lot[]>(`${API}/lots?includeCompleted=${includeCompleted}`);}
  getLot(id: number)   { return this.http.get<LotDetail>(`${API}/lots/${id}`); }
  getEquipment()       { return this.http.get<Tool[]>(`${API}/equipment`); }
  getWip()             { return this.http.get<WipRow[]>(`${API}/dashboard/wip`); }
  getSummary()         { return this.http.get<Summary>(`${API}/dashboard/summary`); }

  hold(id: number, reason: string) { return this.http.post(`${API}/lots/${id}/hold`, { reason }); }
  release(id: number)              { return this.http.post(`${API}/lots/${id}/release`, {}); }

  setToolState(id: number, state: E10State) {
    return this.http.put(`${API}/equipment/${id}/state`, { state });
  }
}