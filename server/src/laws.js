import { clamp } from './rules.js';

/** Seconds a round can last; the middle one is what the open sea uses. */
export const LENGTHS = [180, Number(process.env.ROUND) || 300, 600];
/** Seconds between a change made while the team swims and the moment it counts, so nobody can spring it on a friend. */
export const NOTICE = 10;

/**
 * What the leader of a team may decide, and nothing more: five switches and one of three round lengths.
 *  hidden   team mates are not pointed out to each other, and do not start side by side
 *  own      the team swims in a sea of its own; settled before the first dive
 *  versus   the team splits into two sides who hunt each other (own sea only); settled before the first dive
 *  friends  team mates can eat each other
 *  calm     computer fish leave people alone    (own sea only)
 *  round    which of LENGTHS a round lasts      (own sea only)
 * Everyone else in the open sea keeps the ordinary rules whatever a leader picks.
 */
export const plain = () => ({ own: false, friends: false, calm: false, hidden: false, versus: false, round: 1 });
export const same = (a, b) => a.own === b.own && a.friends === b.friends && a.calm === b.calm && a.hidden === b.hidden && a.versus === b.versus && a.round === b.round;
/** The wish of a leader, cut down to what is allowed right now. */
export function allowed(want, live, started) {
  const versus = started ? live.versus : !!want.versus, own = started ? live.own : !!want.own || versus; return { own, versus, friends: !!want.friends, hidden: !!want.hidden, calm: own && !!want.calm, round: own ? clamp(want.round | 0, 0, LENGTHS.length - 1) : 1 };
}
