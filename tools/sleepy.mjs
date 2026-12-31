// A server that behaves like a free host (Render) after a quiet time: the first knock gets 503, the next ones hang until it is awake (20 s), then everything goes on to localhost:8090.
//   node tools/sleepy.mjs      used by tools/test-sleepy.sh
import net from 'node:net';
let first = 0, n = 0;
net.createServer((c) => {
  first ||= Date.now(); const k = ++n, left = first + 20_000 - Date.now(); c.on('error', () => {});
  if (left > 0 && k === 1) return c.once('data', () => c.end('HTTP/1.1 503 Service Unavailable\r\nContent-Length: 0\r\nConnection: close\r\n\r\n'));
  c.pause(); setTimeout(() => { const s = net.connect(8090, '127.0.0.1'); s.on('error', () => c.destroy()); c.on('close', () => s.destroy()); c.pipe(s); s.pipe(c); c.resume(); }, Math.max(0, left));
}).listen(8097, '127.0.0.1');
setTimeout(() => process.exit(), 180_000);
