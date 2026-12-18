"""Crossfire / Protect Casters from HexField, HexBattle and BattleHex."""
from math import sqrt

board = {(q, r) for r in range(-3,4) for q in range(-6,7) if abs(2*q+r)<=10}
cover = {(-1,0),(0,0),(1,0)}
rocks = {(-2,-2),(2,2)}
free = board - rocks - cover
heroes = {(-2,0),(-3,0),(-3,-1),(-4,1)}
band = {(0,-3),(4,-2),(5,0),(4,2),(3,3)}
route = [(-2,0),(-1,-1),(0,-1),(1,-1)]

def distance(a,b):
    q,r = a[0]-b[0],a[1]-b[1]
    return max(abs(q),abs(r),abs(q+r))

def point(h):
    q,r = h
    return (1.56*(q+r*.5),1.56*r*sqrt(3)/2)

def reachable(start,tiles):
    queue = [start]
    for a in queue:
        queue.extend(b for b in tiles if b not in queue and distance(a,b)==1)
    return set(queue)

def verify():
    assert len(board)==73 and len(free)==68
    assert heroes|band <= free and not heroes & band
    assert reachable(route[0],free)==free
    empty = free - heroes - band
    for spawn in heroes|band:
        assert empty <= reachable(spawn,empty)
    assert route[0] in heroes and set(route[1:])<=empty
    assert len(route)-1==distance(route[0],route[-1])==3
    assert all(distance(a,b)==1 for a,b in zip(route,route[1:]))
    assert all(distance(a,b)>1 for a in route[1:-1] for b in band)
    print('Crossfire OK: 68 connected, nine clear exits, three-step rogue path',route)

if __name__=='__main__':
    verify()
