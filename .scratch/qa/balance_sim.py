"""Falling Knife balance simulator (QA only; not game code).
Ports GameManager / ClownAI / CandleDeck rules with the values stored in GameScene (2026-12-10).
Run:  python balance_sim.py [games]
"""
import random, sys, statistics as st
from collections import Counter

C, J, S, L, D, B, F, T = range(8)   # chart, rumor, halt, lottery, dividend, bond, flip, takeover
NAMES = ["chart", "rumor", "halt", "lottery", "dividend", "bond", "flip", "takeover"]
WEIGHTS = [1, 1, 1, 1, 1, .5, .5, .5]
ROUNDS = [(5, 7), (5, 7), (10, 10)]
CARDS = (2, 8)
THINK, DECLARE, ITEM, REVEAL = 2.0, 0.6, 0.8, 1.0
PLAYER_ACT, PLAYER_ITEM = 4.0, 4.0   # assumption: human seconds per trade / per item


class P:
    def __init__(s, bal, cap):
        s.bal = s.start = bal; s.cap = cap; s.items = []; s.halted = False; s.got = set(); s.lost_grant = 0

    def can(s, i):
        if i in (D, B): return 'heal' not in s.got
        return i not in s.got if i in (S, T) else True

    def give(s):
        w = [WEIGHTS[i] if s.can(i) else 0 for i in range(8)]
        i = random.choices(range(8), w)[0]
        if len(s.items) >= s.cap:
            s.lost_grant += 1; return False
        s.items.append(i)
        if i in (D, B): s.got.add('heal')
        elif i in (S, T): s.got.add(i)
        return True

    def heal(s, n): s.bal = min(s.start, s.bal + n)
    def hit(s, n): s.bal = max(0, s.bal - n)


def clown_target(items, me, opp, known):
    if known is None and C in items: return C
    if not opp.halted and S in items: return S
    if J in items: return J
    if me.bal < me.start and D in items: return D
    if 2 <= me.bal <= 3 and B in items: return B
    if me.bal <= 3 and L in items: return L
    if T in items:
        rest = list(items); rest.remove(T)
        if clown_target(rest, me, opp, known) is not None: return T
    return None


def clown_ai(g, me, opp, known, flip_down=True):
    it = me.items
    if known == 'D' and F in it and flip_down: return ('item', F)
    if known: return ('act', 'buy' if known == 'U' else 'sell')
    if C in it: return ('item', C)
    if S in it and not opp.halted: return ('item', S)
    if T in it:
        t = clown_target(opp.items, me, opp, known)
        if t is not None: return ('take', t)
    if me.bal <= 3 and me.bal < me.start and D in it: return ('item', D)
    if 2 <= me.bal <= 3 and B in it: return ('item', B)
    if me.bal <= 3 and L in it: return ('item', L)
    if g.deck.count('D') / len(g.deck) >= .5:
        return ('item', J) if J in it else ('act', 'sell')
    return ('act', 'buy')


def clown_fixed(g, me, opp, known): return clown_ai(g, me, opp, known, flip_down=False)


# ---- player models ----
def p_random(g, me, opp, known):
    usable = [i for i in me.items if i != T and not (i == S and opp.halted) and not (i == D and me.bal == me.start)]
    if usable and random.random() < .3: return ('item', random.choice(usable))
    if known: return ('act', 'buy' if known == 'U' else 'sell')
    return ('act', random.choice(['buy', 'sell']))


def p_always_sell(g, me, opp, known): return ('act', 'sell')
def p_always_buy(g, me, opp, known): return ('act', 'buy')


def p_nocount(g, me, opp, known):
    """casual: remembers only the mix shown at the last fill, uses items sensibly"""
    r = g.fill_ratio
    return smart(g, me, opp, known, r, combo=False)


def p_count(g, me, opp, known):
    """counts cards exactly, uses items sensibly, no combos"""
    return smart(g, me, opp, known, g.deck.count('D') / len(g.deck), combo=False)


def p_combo(g, me, opp, known):
    """counts cards and combines chart + flip to land leveraged hits"""
    return smart(g, me, opp, known, g.deck.count('D') / len(g.deck), combo=True)


def p_count_noitem(g, me, opp, known):
    return ('act', 'sell' if g.deck.count('D') / len(g.deck) >= .5 else 'buy')


def smart(g, me, opp, known, r, combo):
    it = me.items
    if r in (0, 1) and combo: known = known or ('D' if r == 1 else 'U')
    if combo and known == 'U' and F in it and (g.lev >= 2 or 1 + g.lev >= opp.bal): return ('item', F)
    if known: return ('act', 'buy' if known == 'U' else 'sell')
    if D in it and me.bal < me.start: return ('item', D)
    if S in it and not opp.halted: return ('item', S)
    if C in it: return ('item', C)
    if T in it:
        for t in (C, S, D, J, L):
            if t in opp.items and not (t == S and opp.halted) and not (t == D and me.bal == me.start): return ('take', t)
    if L in it: return ('item', L)
    if B in it and 2 <= me.bal <= me.start - 2: return ('item', B)
    if J in it and .35 < r < .65: return ('item', J)
    return ('act', 'sell' if r >= .5 else 'buy')


class Game:
    def __init__(g, player, clown, first='P', start_round=0, rounds=None):
        g.ai = {'P': player, 'C': clown}; g.first = first
        g.rounds = rounds or range(3); g.time = 0; g.log = Counter(); g.round_wins = []; g.round_time = []
        g.chain = 0; g.max_chain = 0; g.wait = 0; g.max_wait = 0; g.reloads = 0; g.left = []; g.lost = []
        g.flip_waste = 0; g.flip_waste_lev = []; g.dmg = Counter(); g.trades = 0

    def fill(g, start):
        n = random.randint(*CARDS); d = random.randint(1, n - 1)
        g.deck = ['D'] * d + ['U'] * (n - d); random.shuffle(g.deck)
        g.fill_ratio = d / n
        g.time += (n * .18 + .9 * 1.5 + .4) if start else (n * .12 + .6 * 1.5 + .4)
        k = random.randint(4, 8) if start and g.r >= 1 else 2
        for p in (g.p['P'], g.p['C']):
            for _ in range(k): p.give()
        if not start: g.reloads += 1

    def effect(g, who, i):
        me, opp = g.p[who], g.p['C' if who == 'P' else 'P']
        if i == C: g.known[who] = g.deck[0]
        elif i == J:
            g.deck.pop(0); g.known = {'P': None, 'C': None}
            if not g.deck: g.fill(False)
        elif i == S: opp.halted = True
        elif i == L:
            x = random.randrange(4)
            if x == 0: me.heal(1)
            elif x == 1: g.lev = min(3, g.lev + 1)
            elif x == 2: me.give()
        elif i == D: me.heal(1)
        elif i == B:
            if random.random() < .5: me.heal(2)
            else: me.hit(1)
        elif i == F:
            g.deck[0] = 'U' if g.deck[0] == 'D' else 'D'
            for k in g.known:
                if g.known[k]: g.known[k] = g.deck[0]

    def play_round(g, r):
        g.r = r; t0 = g.time
        bal = random.randint(*ROUNDS[r]); cap = 8 if r else 4
        g.p = {'P': P(bal, cap), 'C': P(bal, cap)}
        g.lev = 0; g.known = {'P': None, 'C': None}; cur = g.first
        g.fill(True); g.wait = 0
        for step in range(5000):
            other = 'C' if cur == 'P' else 'P'
            me, opp = g.p[cur], g.p[other]
            mv = g.ai[cur](g, me, opp, g.known[cur])
            if mv[0] != 'act':
                dt = PLAYER_ITEM if cur == 'P' else THINK + ITEM
                g.time += dt
                if cur == 'C':
                    g.wait += dt; g.chain += 1; g.max_chain = max(g.max_chain, g.chain)
                    if mv[1] == F and g.known['C'] == 'D': g.flip_waste += 1; g.flip_waste_lev.append(g.lev)
                g.log[(cur, NAMES[mv[1]] if mv[0] == 'item' else 'takeover')] += 1
                if mv[0] == 'item':
                    me.items.remove(mv[1]); g.effect(cur, mv[1])
                else:
                    me.items.remove(T); t = mv[1]
                    while t is not None:
                        opp.items.remove(t)
                        if t != T: g.effect(cur, t); break
                        t = clown_target(opp.items, me, opp, g.known[cur])
                if me.bal == 0: break
                continue
            if cur == 'P':
                g.max_wait = max(g.max_wait, g.wait); g.wait = 0; g.time += PLAYER_ACT + REVEAL
            else:
                g.time += THINK + DECLARE + REVEAL; g.wait += THINK + DECLARE + REVEAL; g.chain = 0
            g.trades += 1
            c = g.deck.pop(0); g.known = {'P': None, 'C': None}
            passed = True
            if mv[1] == 'buy':
                if c == 'U': g.lev = min(3, g.lev + 1); passed = False
                else: me.hit(1 + g.lev); g.dmg[1 + g.lev] += 1; g.lev = 0
            elif c == 'D': opp.hit(1 + g.lev); g.dmg[1 + g.lev] += 1; g.lev = 0
            if me.bal == 0 or opp.bal == 0: break
            if passed:
                if opp.halted: opp.halted = False
                else: cur = other
            if not g.deck: g.fill(False)
        g.max_wait = max(g.max_wait, g.wait)
        g.left.append(Counter(g.p['C'].items)); g.lost.append((r, g.p['P'].lost_grant, g.p['C'].lost_grant))
        g.round_time.append((r, g.time - t0))
        win = g.p['C'].bal == 0
        g.round_wins.append((r, win)); return win

    def run(g):
        for r in g.rounds:
            if not g.play_round(r): return False
        return True


def pct(x, q): x = sorted(x); return x[int(q * (len(x) - 1))]


def main():
    n = int(sys.argv[1]) if len(sys.argv) > 1 else 20000
    random.seed(1)
    print(f"games per row: {n}\n\n[1] win rate by player model (each round measured alone; 'game' = 3 in a row, played through)")
    print(f"{'player':14}{'R1':>7}{'R2':>7}{'R3':>7}{'game':>7}  full-game minutes of WINS p10/p50/p90")
    for name, f in [('random', p_random), ('always buy', p_always_buy), ('always sell', p_always_sell), ('count, no item', p_count_noitem),
                    ('no counting', p_nocount), ('clown mirror', clown_ai), ('counting', p_count), ('count+combo', p_combo)]:
        rr = []
        for r in range(3): rr.append(sum(Game(f, clown_ai).play_round(r) for _ in range(n)) / n)
        gs = [Game(f, clown_ai) for _ in range(n)]; w = [g.run() for g in gs]
        tm = [g.time / 60 for g, x in zip(gs, w) if x] or [0]
        print(f"{name:14}" + ''.join(f"{100*x:6.1f}%" for x in rr) + f"{100*sum(w)/n:6.1f}%  {pct(tm,.1):.1f}/{pct(tm,.5):.1f}/{pct(tm,.9):.1f}")
    print("\n[2] first move (mirror vs mirror, player win rate)")
    for first in 'PC':
        print(' first =', first, [f"{100*sum(Game(clown_ai, clown_ai, first).play_round(r) for _ in range(n))/n:.1f}%" for r in range(3)])
    print("\n[3] clown flipping a known Down (current rule) vs selling it: player 'counting' win rate")
    for nm, c in (('current', clown_ai), ('sell instead', clown_fixed)):
        print(f"  {nm:13}", [f"{100*sum(Game(p_count, c).play_round(r) for _ in range(n))/n:.1f}%" for r in range(3)])
    gs = [Game(p_count, clown_ai) for _ in range(n)]
    for g in gs: g.run()
    lv = Counter(x for g in gs for x in g.flip_waste_lev); k = sum(lv.values())
    print("  clown flips a known Down, leverage at that moment:", {a: f"{100*b/k:.0f}%" for a, b in sorted(lv.items())}, f"per game {k/n:.2f}")
    print("\n[4] per-round time (min) p10/p50/p90, player 'counting', human time assumed", PLAYER_ACT, "s")
    for r in range(3):
        t = [y / 60 for g in gs for x, y in g.round_time if x == r]
        print(f"  R{r+1}: {pct(t,.1):.1f}/{pct(t,.5):.1f}/{pct(t,.9):.1f}  reached by {100*len(t)/n:.0f}%")
    print("\n[5] waiting: longest stretch without player input per round, and clown item chain")
    for r in range(3):
        a = [Game(p_count, clown_ai) for _ in range(n)]
        for g in a: g.play_round(r)
        print(f"  R{r+1}: longest wait p50/p90 = {pct([g.max_wait for g in a],.5):.1f}/{pct([g.max_wait for g in a],.9):.1f} s, item chain p50/p90 = "
              f"{pct([g.max_chain for g in a],.5)}/{pct([g.max_chain for g in a],.9)}, reloads mean {st.mean(g.reloads for g in a):.1f}, trades mean {st.mean(g.trades for g in a):.1f}, "
              f"clown lost grants {st.mean(g.lost[0][2] for g in a):.2f}, clown unused items {sum((g.left[0] for g in a), Counter()).total()/n:.2f}")
        left = sum((g.left[0] for g in a), Counter()); tot = left.total()
        print("      unused:", {NAMES[i]: f"{100*c/tot:.0f}%" for i, c in left.most_common()})
    d = sum((g.dmg for g in gs), Counter()); k = d.total()
    print("\n[6] hit size distribution:", {a: f"{100*b/k:.0f}%" for a, b in sorted(d.items())})
    print("\n[7] share of fills that are decided from the start")
    x = Counter()
    for _ in range(200000):
        m = random.randint(*CARDS); e = random.randint(1, m - 1); q = e / m
        x['2 cards'] += m == 2; x['ratio<=25% or >=75%'] += q <= .25 or q >= .75
    print("  ", {a: f"{b/2000:.0f}%" for a, b in x.items()})


if __name__ == '__main__': main()
