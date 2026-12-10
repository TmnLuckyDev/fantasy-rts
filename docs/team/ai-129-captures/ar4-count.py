import sys
from PIL import Image
im=Image.open(sys.argv[1]).convert('RGB');px=im.load();W,H=im.size
def blue(p): r,g,b=p; return b>140 and r<110 and b-r>70
def red(p): r,g,b=p; return r>170 and g<120 and b<100 and r-g>70
def grass(p): r,g,b=p; return g>r+15 and g>b+8
def cnt(cx,cy,fn):
    n=t=0
    for y in range(cy-60,cy+40):
        for x in range(cx-62,cx+63):
            p=px[x,y]
            if grass(p) or sum(p)<45: continue
            t+=1;n+=fn(p)
    return n,t
for cy in (1209,1308,1407,1504):
    s=cnt(563,cy,blue)
    best=max((cnt(563-d,cy,blue),d) for d in range(250,420,5))
    g=cnt(563+105,cy,red)
    print(cy,'struck',s,'%.0f%%'%(100*s[0]/s[1]),'unstruck',best[0],best[1],'%.0f%%'%(100*best[0][0]/best[0][1]),'ratio %.0f%%'%(100*s[0]/best[0][0]),'grunt red',g)
