// Fills rooms with fake players for a few seconds and reports what they cost: node test/load.js 30 10
import WebSocket from 'ws';
import { start } from '../src/index.js';
const n = Number(process.argv[2]) || 30, secs = Number(process.argv[3]) || 10, s = await start(0, '127.0.0.1'); let bytes = 0, shots = 0, closed = 0; const all = [];
for (let i = 0; i < n; i++) { const ws = new WebSocket(`ws://127.0.0.1:${s.port}/play`); ws.on('open', () => { const b = Buffer.alloc(16); b.set([1, 2, i, i, i, i, i, 0]); ws.send(b); }); ws.on('message', d => { bytes += d.length; if (d[0] === 11) shots++; if (d[0] === 17) ws.send(Buffer.from([4])); }); ws.on('close', () => closed++); ws.on('error', e => console.log(e.message)); all.push(ws); }
await new Promise(r => setTimeout(r, 1000)); bytes = shots = 0; const cost = { ms: 0, n: 0, worst: 0 }; for (const r of s.rooms.values()) { const step = r.step.bind(r); r.step = dt => { const t = performance.now(); step(dt); const d = performance.now() - t; cost.ms += d; cost.n++; cost.worst = Math.max(cost.worst, d); }; }
let k = 0; const steer = setInterval(() => { k++; all.forEach((ws, i) => { if (ws.readyState !== 1) return; const a = Math.sin(k * 0.03 + i) * 3 + i, b = Buffer.alloc(6); b[0] = 2; b.writeInt8(Math.round(Math.cos(a) * 127), 3); b.writeInt8(Math.round(Math.sin(a) * 127), 4); b[5] = k % 60 === 0 ? 1 : 0; ws.send(b); }); }, 50);
await new Promise(r => setTimeout(r, secs * 1000)); clearInterval(steer);
console.log(`${n} players in ${s.rooms.size} room(s): ${(shots / n / secs).toFixed(1)} snapshots/s each, ${(bytes / n / secs / 1024).toFixed(1)} KB/s each, step ${(cost.ms / cost.n).toFixed(2)} ms (worst ${cost.worst.toFixed(1)}), ${closed} dropped, memory ${(process.memoryUsage().rss / 1048576).toFixed(0)} MB`);
for (const ws of all) ws.terminate(); await s.stop(); process.exit(0);
