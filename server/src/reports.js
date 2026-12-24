import { createHash, randomBytes } from 'node:crypto';
import { plain } from './names.js';

/** Different places that must complain before a typed name goes for everyone, how long that lasts, and how many names are remembered. */
export const ENOUGH = Number(process.env.REPORTS) || 2, KEEP_MS = 24 * 3600000, MOST = 2000;

/** Names players have complained about. Memory only, and only as salted marks: neither the name nor the address of who complained is kept, and the marks go after a day. */
export class Reports {
  constructor() { this.names = new Map(); this.salt = randomBytes(16); }
  mark(s) { return createHash('sha256').update(this.salt).update(s).digest('base64').slice(0, 16); }
  /** Spaces, case and punctuation do not make it another name. */
  key(name) { return this.mark(plain(name).replace(/[^a-z0-9\u0621-\u064A]/g, '')); }
  gone(name) { const r = name && this.names.get(this.key(name)); return !!r && r.gone; }
  /** True when this complaint is the one that takes the name away. */
  add(name, from, now = Date.now()) {
    const k = this.key(name); let r = this.names.get(k); if (!r) { if (this.names.size >= MOST) this.names.delete(this.names.keys().next().value); r = { by: new Set(), at: now, gone: false }; this.names.set(k, r); }
    if (r.gone) return false; r.by.add(this.mark(String(from))); r.at = now; return r.gone = r.by.size >= ENOUGH;
  }
  sweep(now = Date.now()) { for (const [k, r] of this.names) if (now - r.at > KEEP_MS) this.names.delete(k); }
}
