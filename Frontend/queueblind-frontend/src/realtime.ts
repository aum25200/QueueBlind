import { Injectable } from '@angular/core';
import { HubConnection, HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { API, Status } from './api';

@Injectable({providedIn:'root'})
export class Realtime {
  private connection?: HubConnection;
  private generation = 0;
  private timer?: ReturnType<typeof setTimeout>;
  start(groups: string[], callback: (status: Status) => void) {
    this.stop();
    const generation = this.generation;
    const connection = new HubConnectionBuilder().withUrl(API + '/hubs/queue')
      .withAutomaticReconnect().configureLogging(LogLevel.Warning).build();
    this.connection = connection;
    const subscribe = async () => {
      for (const id of groups) await connection.invoke('SubscribeArea', id);
    };
    const connect = async () => {
      try {
        await connection.start();
        if (generation !== this.generation) { await connection.stop(); return; }
        await subscribe();
      } catch {
        if (generation === this.generation) this.timer = setTimeout(() => void connect(), 5000);
      }
    };
    connection.on('QueueUpdated', callback);
    connection.on('WaitTimeChanged', callback);
    connection.on('QueueAlert', () => undefined);
    connection.on('LocationStatusChanged', () => undefined);
    connection.onreconnected(() => void subscribe().catch(() => undefined));
    connection.onclose(() => {
      if (generation === this.generation) this.timer = setTimeout(() => void connect(), 5000);
    });
    void connect();
  }
  stop() {
    this.generation++;
    if (this.timer) clearTimeout(this.timer);
    if (this.connection) { const c = this.connection; this.connection = undefined; void c.stop(); }
  }
}
