// A mobile line between the game and a local server: delay each way with jitter. node test/slowline.js 8788 8787 60 40
import net from 'node:net';
const [from, to, ms, jitter] = process.argv.slice(2).map(Number);
const pour = (a, b) => { let due = 0; a.on('data', d => { due = Math.max(due, Date.now() + ms + Math.random() * jitter); setTimeout(() => b.destroyed || b.write(d), due - Date.now()); }); a.on('close', () => b.destroy()); a.on('error', () => {}); };
net.createServer(a => { const b = net.connect(to, '127.0.0.1'); a.setNoDelay(true); b.setNoDelay(true); pour(a, b); pour(b, a); }).listen(from, '127.0.0.1');
