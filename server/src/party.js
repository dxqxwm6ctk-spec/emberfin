import { randomInt } from 'node:crypto';
import { lobby, mates, ranks } from './wire.js';

export const PARTY_MAX = 6, KEEP_MS = 5 * 60000;

/** Friends who found each other by a five-digit code. They wait together, then share one sea and never eat each other. */
export class Parties {
  constructor() { this.byCode = new Map(); this.nextId = 1; }
  create(code = 0) {
    if (this.byCode.size >= 2000) return null; while (!code || this.byCode.has(code)) code = randomInt(10000, 100000); const p = { id: this.nextId, code, members: new Set(), leader: null, started: false, room: null, emptyAt: 0 };
    this.nextId = this.nextId % 65535 + 1; this.byCode.set(code, p); return p;
  }
  /** Null when there is no such team, false when it is full. */
  join(client, code) { const p = this.byCode.get(code); if (!p) return null; if (p.members.size >= PARTY_MAX) return false; this.add(p, client); return p; }
  add(p, client) { p.members.add(client); p.leader ??= client; client.party = p; this.tell(p); }
  leave(client) { const p = client.party; if (!p) return; client.party = null; p.members.delete(client); if (p.leader === client) p.leader = p.members.values().next().value ?? null; if (!p.members.size) p.emptyAt = Date.now(); this.tell(p); }
  tell(p) { for (const c of p.members) { c.send(mates(p)); c.send(ranks(p)); c.send(lobby(p, c)); } }
  sweep(now = Date.now()) { for (const p of this.byCode.values()) if (!p.members.size && now - p.emptyAt > KEEP_MS) this.byCode.delete(p.code); }
}
