import { writeFileSync } from 'node:fs';
if (process.env['API_URL']) {
  const url = new URL(process.env['API_URL']);
  if (!['https:', 'http:'].includes(url.protocol)) throw new Error('API_URL must be an HTTP URL');
  writeFileSync(new URL('../public/config.js', import.meta.url), 'window.QUEUEBLIND_API = ' + JSON.stringify(url.href.replace(/\/$/, '')) + ';');
}
