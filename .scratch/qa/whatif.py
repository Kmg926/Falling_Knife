"""What-if checks for the QA report. Uses balance_sim.py. Run: python whatif.py"""
import random
import balance_sim as b
N = 10000
random.seed(2)

class ListRatio(list): pass

def clown_nocount(g, me, opp, known):
    """same rules, but decides from the mix shown at the last fill instead of exact remaining cards"""
    mv = b.clown_ai(g, me, opp, known)
    if mv[0] == 'act' and not known:
        return ('act', 'sell' if g.fill_ratio >= .5 else 'buy')
    return mv

def play(player, clown, handicap=(0, 0, 0)):
    wins = [0, 0, 0]; tot = [0, 0, 0]; full = 0
    for _ in range(N):
        ok = True
        for r in range(3):
            g = b.Game(player, clown); fill = g.fill
            def patched(start, g=g, fill=fill, h=handicap[r]):
                if start: g.p['C'].bal = g.p['C'].start = g.p['C'].start - h
                fill(start)
            g.fill = patched
            tot[r] += 1
            if g.play_round(r): wins[r] += 1
            else: ok = False; break
        full += ok
    return [f"{100*w/max(1,t):.0f}%" for w, t in zip(wins, tot)], f"game {100*full/N:.1f}%"

for pn, p in (('casual (no counting)', b.p_nocount), ('counting', b.p_count)):
    print(pn)
    print('  now                         ', *play(p, b.clown_ai))
    print('  clown also does not count   ', *play(p, clown_nocount))
    print('  clown balance -2/-1/0       ', *play(p, b.clown_ai, (2, 1, 0)))
    print('  both                        ', *play(p, clown_nocount, (2, 1, 0)))
for name, t in (('now 2.0/0.8', (2.0, .8)), ('1.2/0.6', (1.2, .6))):
    b.THINK, b.ITEM = t
    for r in (1, 2):
        a = [b.Game(b.p_count, b.clown_ai) for _ in range(N // 2)]
        for g in a: g.play_round(r)
        w = [g.max_wait for g in a]
        print(f"think/item {name}: R{r+1} longest clown stretch p50/p90 {b.pct(w,.5):.0f}/{b.pct(w,.9):.0f} s")
