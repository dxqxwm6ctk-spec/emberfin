"""Builds the two Arabic weights from Noto Sans Arabic (SIL OFL). TextMesh Pro does not shape text, so every joined form
gets its Unicode presentation-form code point and the game picks the right one itself. Usage: python arabic_font.py NotoSansArabic.woff2"""
import sys, unicodedata, os
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer
from fontTools import subset
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Lumivore/Art/Fonts')
def make(name, wght):
    f = TTFont(sys.argv[1]); f = instancer.instantiateVariableFont(f, {'wght': wght, 'wdth': 100}); f.flavor = None
    cmap = f.getBestCmap(); single = {}; liga = {}
    for fr in f['GSUB'].table.FeatureList.FeatureRecord:
        for li in fr.Feature.LookupListIndex:
            for st in f['GSUB'].table.LookupList.Lookup[li].SubTable:
                st = getattr(st, 'ExtSubTable', st)
                if fr.FeatureTag in ('init', 'medi', 'fina') and hasattr(st, 'mapping'): single.setdefault(fr.FeatureTag, {}).update(st.mapping)
                if fr.FeatureTag in ('rlig', 'liga') and hasattr(st, 'ligatures'):
                    for a, ls in st.ligatures.items():
                        for l in ls: liga[(a, *l.Component)] = l.LigGlyph
    tag = {'<initial>': 'init', '<medial>': 'medi', '<final>': 'fina'}; add = {}; miss = []
    for cp in list(range(0xFB50, 0xFBB0)) + list(range(0xFE80, 0xFEFD)):
        d = unicodedata.decomposition(chr(cp)).split()
        if not d or cp in cmap: continue
        base = [cmap.get(int(x, 16)) for x in d[1:]]; g = None
        if len(base) == 1: g = base[0] if d[0] == '<isolated>' else single.get(tag[d[0]], {}).get(base[0])
        elif len(base) == 2 and None not in base:
            first = single['medi' if d[0] == '<final>' else 'init'].get(base[0]); g = liga.get((first, single['fina'].get(base[1])))
        if g: add[cp] = g
        else: miss.append(hex(cp))
    for t in f['cmap'].tables:
        if t.isUnicode(): t.cmap.update(add)
    keep = list(range(0x600, 0x700)) + list(range(0xFB50, 0xFBB0)) + list(range(0xFE80, 0xFEFD)) + [0x20]
    o = subset.Options(); o.layout_features = []; o.name_IDs = ['*']; s = subset.Subsetter(o); s.populate(unicodes=keep); s.subset(f)
    h, w = f['hhea'], f['OS/2'] # the source leaves room for stacked vowel marks, which the game never draws
    h.ascent = w.sTypoAscender = w.usWinAscent = 1020; h.descent = w.sTypoDescender = -420; w.usWinDescent = 420; h.lineGap = w.sTypoLineGap = 0
    for r in f['name'].names:
        if r.nameID in (1, 4, 6, 16): r.string = f'Emberfin-Arabic-{name}'
    p = os.path.join(OUT, f'Lumivore-Arabic-{name}.ttf'); f.save(p); print(p, os.path.getsize(p), 'forms added', len(add), 'missing', [m for m in miss if int(m, 16) >= 0xFE80])
make('Display', 760); make('Text', 560)
