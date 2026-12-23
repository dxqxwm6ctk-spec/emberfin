#!/bin/bash
# sheets.sh OUT NAME cols width pattern: contact sheet of bot photographs
python - "$@" <<'P'
import sys,glob
from PIL import Image,ImageDraw
o,n,c,w,p=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4]),sys.argv[5:]
fs=sorted(sum([glob.glob(f'Build/shots/{o}/{q}.png') for q in p],[])); 
if not fs: sys.exit('no shots')
a=Image.open(fs[0]); h=w*a.height//a.width; s=Image.new('RGB',(c*w,-(-len(fs)//c)*h))
for i,f in enumerate(fs): m=Image.open(f).convert('RGB').resize((w,h)); ImageDraw.Draw(m).text((8,h-16),f.replace('\\','/').split('/')[-1][:-4],fill='yellow'); s.paste(m,(i%c*w,i//c*h))
s.save(f'Build/shots/{n}.jpg',quality=88); print(n,len(fs),s.size)
P
