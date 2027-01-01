import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import assert from 'node:assert/strict';
const api = process.env.QUEUEBLIND_TEST_URL || 'http://localhost:5000';
const login = await fetch(api + '/api/auth/login', { method: 'POST', headers: {'Content-Type':'application/json'},
  body: JSON.stringify({email:'staff@queueblind.local', password:'QueueBlindDemo!2027'}) });
assert.equal(login.status, 200);
const {token} = await login.json();
const headers = {'Content-Type':'application/json', Authorization:'Bearer ' + token};
const sites = await (await fetch(api + '/api/staff/locations', {headers})).json();
const area = sites[0].areas[0].id;
const hub = new HubConnectionBuilder().withUrl(api + '/hubs/queue').configureLogging(LogLevel.Warning).build();
let resolveEvent;
const received = new Promise(resolve => { resolveEvent = resolve; });
hub.on('QueueUpdated', value => { if (value.areaId === area && value.count === 17) resolveEvent(value); });
hub.on('WaitTimeChanged', () => {});
hub.on('QueueAlert', () => {});
hub.on('LocationStatusChanged', () => {});
let timer;
try {
  await hub.start();
  await hub.invoke('SubscribeArea', area);
  const update = await fetch(api + '/api/locations/areas/' + area + '/staff', {
    method:'POST', headers, body:JSON.stringify({count:17}) });
  assert.equal(update.status, 200);
  const event = await Promise.race([received, new Promise((_, reject) => {
    timer = setTimeout(() => reject(new Error('QueueUpdated was not received')), 15000);
  })]);
  assert.equal(event.areaId, area);
  console.log('SignalR queue update received');
} finally {
  clearTimeout(timer);
  await hub.stop();
}
