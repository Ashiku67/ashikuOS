# Makes the interface fonts in data/fonts from Inter (SIL Open Font License, see tools/inter/LICENSE.txt).
# Windows hinting is removed so letters keep their drawn shape, strokes are a touch heavier and spacing is tighter.
# Plain Python, nothing to install: python tools/make-fonts.py
import os, struct
here = os.path.dirname(os.path.abspath(__file__)); src = os.path.join(here, 'inter'); out = os.path.join(here, '..', 'data', 'fonts')
P, U = struct.pack, struct.unpack

def tables(path):
    b = open(path, 'rb').read(); n = U('>H', b[4:6])[0]; t = {}
    for i in range(n):
        tag, _, o, l = U('>4sIII', b[12 + 16 * i:28 + 16 * i]); t[tag.decode()] = b[o:o + l]
    return t

def glyphs(t):
    n = U('>H', t['maxp'][4:6])[0]; long = U('>h', t['head'][50:52])[0]
    loca = U('>%dI' % (n + 1), t['loca'][:4 * n + 4]) if long else [x * 2 for x in U('>%dH' % (n + 1), t['loca'][:2 * n + 2])]
    return [parse(t['glyf'][loca[i]:loca[i + 1]]) for i in range(n)]

def parse(b):
    if not b: return None
    nc = U('>h', b[:2])[0]
    if nc < 0:
        p, parts = 10, []
        while True:
            f, g = U('>HH', b[p:p + 4]); p += 4
            if f & 1: a = list(U('>hh', b[p:p + 4])); p += 4
            else: a = list(U('>bb', b[p:p + 2])); p += 2
            k = 2 if f & 8 else 4 if f & 0x40 else 8 if f & 0x80 else 0
            parts.append([f, g, a, b[p:p + k]]); p += k
            if not f & 0x20: break
        return ('c', list(U('>4h', b[2:10])), parts)
    ends = list(U('>%dH' % nc, b[10:10 + 2 * nc])); p = 10 + 2 * nc; p += 2 + U('>H', b[p:p + 2])[0]
    n = ends[-1] + 1 if ends else 0; fl = []
    while len(fl) < n:
        f = b[p]; p += 1; fl.append(f)
        if f & 8: fl += [f] * b[p]; p += 1
    axes = []
    for short, same in ((2, 16), (4, 32)):
        v, c = 0, []
        for f in fl:
            if f & short: v += b[p] if f & same else -b[p]; p += 1
            elif not f & same: v += U('>h', b[p:p + 2])[0]; p += 2
            c.append(v)
        axes.append(c)
    return ('s', ends, [f & 0x41 for f in fl], axes[0], axes[1])

def mix(a, b, k):
    if a is None or b is None or a[0] != b[0]: return a
    m = lambda x, y: int(round(x + (y - x) * k))
    if a[0] == 's':
        # Same number of points is not enough: if any point jumps, the two drawings start in different places.
        if a[1] != b[1] or max(abs(x - y) for i in (3, 4) for x, y in zip(a[i], b[i])) > 130: return a
        return ('s', a[1], a[2], [m(*q) for q in zip(a[3], b[3])], [m(*q) for q in zip(a[4], b[4])])
    if [q[1] for q in a[2]] != [q[1] for q in b[2]]: return a
    return ('c', [m(*q) for q in zip(a[1], b[1])], [[q[0], q[1], [m(*z) for z in zip(q[2], r[2])] if q[0] & 2 else q[2], q[3]] for q, r in zip(a[2], b[2])])

def stretch(g, k):
    if g is None or k == 1: return g
    if g[0] == 's': return ('s', g[1], g[2], g[3], [int(round(y * k)) for y in g[4]])
    b = g[1]; return ('c', [b[0], int(round(b[1] * k)), b[2], int(round(b[3] * k))], [[f, i, [a[0], int(round(a[1] * k))] if f & 2 else a, x] for f, i, a, x in g[2]])

def pack(g):
    if g is None: return b''
    if g[0] == 'c':
        o = P('>h4h', -1, *g[1])
        for f, i, a, x in g[2]: o += P('>HH', (f | 1) & ~0x100, i) + P('>hh' if f & 2 else '>HH', *a) + x
    else:
        _, ends, on, X, Y = g; o = P('>h4h', len(ends), min(X), min(Y), max(X), max(Y)) + P('>%dH' % len(ends), *ends) + P('>H', 0)
        fl, xs, ys, px, py = [], b'', b'', 0, 0
        for f, x, y in zip(on, X, Y):
            dx, dy, px, py = x - px, y - py, x, y
            if dx == 0: f |= 16
            elif abs(dx) < 256: f |= 2 | (16 if dx > 0 else 0); xs += P('B', abs(dx))
            else: xs += P('>h', dx)
            if dy == 0: f |= 32
            elif abs(dy) < 256: f |= 4 | (32 if dy > 0 else 0); ys += P('B', abs(dy))
            else: ys += P('>h', dy)
            fl.append(f)
        o += bytes(fl) + xs + ys
    return o + b'\0' * (-len(o) % 4)

def names(t, fam, style):
    b = t['name']; _, n, s = U('>3H', b[:6]); keep = {}
    for i in range(n):
        p, e, l, nid, ln, o = U('>6H', b[6 + 12 * i:18 + 12 * i])
        if p == 3 and e == 1 and l == 0x409 and nid in (0, 5, 13, 14): keep[nid] = b[s + o:s + o + ln]
    e = lambda x: x.encode('utf-16-be'); ps = fam.replace(' ', '') + '-' + style; plain = style in ('Regular', 'Bold')
    keep.update({1: e(fam if plain else fam + ' ' + style), 2: e(style if plain else 'Regular'), 3: e(ps), 4: e(fam + ' ' + style), 6: e(ps), 16: e(fam), 17: e(style)})
    rec, data = b'', b''
    for nid in sorted(keep): rec += P('>6H', 3, 1, 0x409, nid, len(keep[nid]), len(data)); data += keep[nid]
    return P('>3H', 0, len(keep), 6 + len(rec)) + rec + data

def checksum(b):
    b += b'\0' * (-len(b) % 4); return sum(U('>%dI' % (len(b) // 4), b)) & 0xffffffff

def build(fam, style, a, b, k, track, tall):
    A, B = tables(os.path.join(src, 'Inter-%s.ttf' % a)), tables(os.path.join(src, 'Inter-%s.ttf' % b))
    G, H = glyphs(A), glyphs(B); same = sum(1 for g, h in zip(G, H) if mix(g, h, 1) is not g or g is None); n = len(G)
    glyf, loca = [], [0]; new = [stretch(mix(g, h, k), tall) for g, h in zip(G, H)]
    for g in new: d = pack(g); glyf.append(d); loca.append(loca[-1] + len(d))
    ma, mb, hm = U('>' + 'Hh' * n, A['hmtx'][:4 * n]), U('>' + 'Hh' * n, B['hmtx'][:4 * n]), b''
    for i, g in enumerate(new):
        adv = ma[2 * i]
        if adv: adv = max(1, int(round(adv + (mb[2 * i] - adv) * k + track)))
        lsb = min(g[3]) if g and g[0] == 's' else g[1][0] if g else 0
        hm += P('>Hh', adv, lsb)
    T = {x: A[x] for x in A if x not in ('fpgm', 'prep', 'cvt ', 'gasp')}
    T.update({'glyf': b''.join(glyf), 'loca': P('>%dI' % (n + 1), *loca), 'hmtx': hm, 'name': names(A, fam, style), 'gasp': P('>4H', 1, 1, 0xffff, 0x000a)})
    h = bytearray(T['head']); h[8:12] = b'\0' * 4; h[50:52] = P('>h', 1); T['head'] = bytes(h)
    m = bytearray(T['maxp']); m[14:28] = P('>7H', 1, 0, 0, 0, 0, 0, 0); T['maxp'] = bytes(m)
    tags = sorted(T); c = len(tags); e = c.bit_length() - 1; head = P('>I4H', 0x10000, c, 16 << e, e, c * 16 - (16 << e)); o = 12 + 16 * c; body = b''
    for x in tags: head += P('>4sIII', x.encode(), checksum(T[x]), o + len(body), len(T[x])); body += T[x] + b'\0' * (-len(T[x]) % 4)
    f = bytearray(head + body); p = o
    for x in tags:
        if x == 'head': f[p + 8:p + 12] = P('>I', (0xB1B0AFBA - checksum(bytes(f))) & 0xffffffff); break
        p += len(T[x]) + (-len(T[x]) % 4)
    name = '%s-%s.ttf' % (fam.replace(' ', ''), style); open(os.path.join(out, name), 'wb').write(f); print(name, len(f), 'blended %d of %d' % (same, n))

for fam, track in (('ashikuOS Text', -4), ('ashikuOS Display', -36)):
    # Text letters are 4.6% taller, so small letters are exactly 7, 8 or 9 pixels high at the sizes UI.Size picks: sharp on ordinary screens.
    text = fam.endswith('Text'); tall = 1.0462 if text else 1
    build(fam, 'Light', 'Light', 'Regular', .3, track, tall)
    build(fam, 'Regular', 'Regular', 'Medium', .55 if text else .2, track, tall)
    build(fam, 'Medium', 'Medium', 'SemiBold', .3 if text else 0, track, tall)
    build(fam, 'SemiBold', 'SemiBold', 'Bold', 0, track, tall)
    build(fam, 'Bold', 'Bold', 'Bold', 0, track, tall)
