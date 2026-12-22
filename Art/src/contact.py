import sys;from PIL import Image
fs=sys.argv[2:];n=len(fs);c=3;S=640;im=Image.new('RGB',(c*S,((n+c-1)//c)*S),(18,70,92))
for i,f in enumerate(fs): a=Image.open(f'../out/env/{f}.png').convert('RGBA');a.thumbnail((S,S));im.paste(a,((i%c)*S+(S-a.width)//2,(i//c)*S+S-a.height),a)
im.save(sys.argv[1])
