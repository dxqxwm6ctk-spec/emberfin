// Names people type. ArenaNames.Clean in the game keeps the same letters; what is allowed is decided here.
export const NAME_MAX = 14;

/** Letters the game can draw (Latin, Arabic), digits and a little punctuation; empty when nothing readable is left. */
export function clean(s) {
  s = String(s).normalize('NFKC').replace(/[\u00C0-\u024F]/g, c => c.normalize('NFD')[0]).replace(/[٠-٩]/g, d => d.charCodeAt(0) - 0x660).replace(/[^A-Za-z0-9 ._\-\u0621-\u063A\u0641-\u064A]/g, '').replace(/ +/g, ' ').trim().slice(0, NAME_MAX).trim();
  return (s.match(/[A-Za-z0-9\u0621-\u064A]/g) ?? []).length >= 2 && !rude(s) ? s : '';
}

// Long words are caught anywhere in a name; short ones only when they stand alone, so "Scunthorpe" and "كسلان" stay fine.
const ANYWHERE = ['fuck', 'bitch', 'nigger', 'nigga', 'faggot', 'whore', 'pussy', 'porn', 'asshole', 'hitler', 'penis', 'vagina', 'شرموط', 'قحبه', 'منيوك', 'منيك', 'عاهره', 'متناك', 'كسمك', 'كساختك', 'زبي'];
const ALONE = ['shit', 'cunt', 'dick', 'cock', 'slut', 'rape', 'rapist', 'nazi', 'fag', 'sex', 'cum', 'isis', 'كس', 'زب', 'طيز', 'نيك', 'شرج', 'سكس', 'خول', 'عرص', 'داعش'];
const LEET = { 0: 'o', 1: 'i', 3: 'e', 4: 'a', 5: 's', 7: 't' };
export const plain = s => s.toLowerCase().replace(/[أإآ]/g, 'ا').replace(/ة/g, 'ه').replace(/ى/g, 'ي');
const once = s => s.replace(/(.)\1+/g, '$1');
export function rude(name) {
  const p = plain(name), leet = p.replace(/[013457]/g, d => LEET[d]);
  for (const s of [p, leet]) {
    const joined = s.replace(/[^a-z\u0621-\u064A]/g, ''), words = s.split(/[^a-z\u0621-\u064A]+/).filter(Boolean); words.push(joined);
    if (ANYWHERE.some(w => joined.includes(w) || once(joined).includes(once(w)))) return true;
    if (words.some(w => ALONE.some(x => w === x || w === 'ال' + x || once(w) === x))) return true;
  }
  return false;
}
