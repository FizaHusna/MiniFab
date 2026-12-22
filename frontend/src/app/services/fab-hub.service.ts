import { Injectable, signal } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { Subject, throttleTime } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class FabHubService {
  private hub = new signalR.HubConnectionBuilder()
    .withUrl('http://localhost:5070/hubs/fab')
    .withAutomaticReconnect()
    .build();

  private changes = new Subject<string>();

  /** true while the browser is connected to the server */
  readonly connected = signal(false);

  /** Fires when anything in the fab changes, at most every 500 ms
      (the simulator can send many events per second) */
  readonly fabChanged$ = this.changes.pipe(
    throttleTime(500, undefined, { leading: true, trailing: true })
  );

  constructor() {
    for (const event of ['lotChanged', 'equipmentChanged', 'measurementAdded']) {
      this.hub.on(event, () => this.changes.next(event));
    }

    this.hub.onreconnecting(() => this.connected.set(false));
    this.hub.onreconnected(() => this.connected.set(true));
    this.hub.onclose(() => this.connected.set(false));

    this.hub.start()
      .then(() => this.connected.set(true))
      .catch(err => console.error('SignalR connection failed', err));
  }
}