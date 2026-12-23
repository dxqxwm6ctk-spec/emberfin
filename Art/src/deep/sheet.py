import sys,glob,os; from PIL import Image
P=os.path.dirname(os.path.abspath(__file__))+'/../../preview/deep/'; n=sys.argv[2:]; w=700;h=400; c=2; S=Image.new('RGB',(w*c,h*len(n)))
for i,x in enumerate(n):
    for k in range(2):
        p=f'{P}{x}_{k}.png'
        if os.path.exists(p): S.paste(Image.open(p).convert('RGB').resize((w,h)),(k*w,i*h))
S.save(P+sys.argv[1]+'.jpg',quality=88)
