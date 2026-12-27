import { randomInt } from 'node:crypto';
import { lobby, mates, ranks, laws } from './wire.js';
import { plain, same, allowed, NOTICE } from './laws.js';

export const PARTY_MAX = 6, KEEP_MS = 5 * 60000;

/** Friends who found each other by a five-digit code. They wait together, then share one sea, and eat each other only if their leader says so. */
export class Parties {
  constructor() { this.byCode = new Map(); this.nextId = 1; }
  create(code = 0) {
    if (this.byCode.size >= 2000) return null; while (!code || this.byCode.has(code)) code = randomInt(10000, 100000); const p = { id: this.nextId, code, members: new Set(), leader: null, started: false, room: null, emptyAt: 0, laws: plain(), next: null, nextAt: 0, crown: 0 /* the secret of a leader whose line dropped */ };
    this.nextId = this.nextId % 65535 + 1; this.byCode.set(code, p); return p;
  }
  /** Null when there is no such team, false when it is full. */
  join(client, code, token = 0) { const p = this.byCode.get(code); if (!p) return null; if (p.members.size >= PARTY_MAX) return false; this.add(p, client, token); return p; }
  add(p, client, token = 0) { p.members.add(client); if (!p.leader || token && token === p.crown) { p.leader = client; p.crown = 0; } client.party = p; this.tell(p); }
  /** A leader who loses the line gets the team back with their fish; one who says goodbye does not. */
  leave(client, dropped = false) { const p = client.party; if (!p) return; client.party = null; p.members.delete(client); if (p.leader === client) { p.crown = dropped ? client.secret : 0; p.leader = p.members.values().next().value ?? null; } if (!p.members.size) p.emptyAt = Date.now(); this.tell(p); }
  tell(p) { for (const c of p.members) { c.send(mates(p)); c.send(ranks(p)); c.send(laws(p)); c.send(lobby(p, c)); } }
  /** Only the leader is listened to. Before the dive a change counts at once; in the water everyone is told and it waits. */
  rule(client, want, now = Date.now()) {
    const p = client.party; if (!p || p.leader !== client) return false; const l = allowed(want, p.laws, p.started); if (same(l, p.next ?? p.laws)) return false;
    if (same(l, p.laws)) p.next = null; else if (p.started) { p.next = l; p.nextAt = now + NOTICE * 1000; } else Object.assign(p.laws, l); this.post(p); return true;
  }
  post(p) { for (const c of p.members) c.send(laws(p)); }
  /** Brings in the changes whose time has come. The laws object is the one the fish and the sea hold, so it is written, not replaced. */
  tick(now = Date.now()) { for (const p of this.byCode.values()) if (p.next && now >= p.nextAt) { Object.assign(p.laws, p.next); p.next = null; this.post(p); } }
  sweep(now = Date.now()) { for (const p of this.byCode.values()) if (!p.members.size && now - p.emptyAt > KEEP_MS) this.byCode.delete(p.code); }
}
