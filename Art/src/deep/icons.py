"""Flat white icons for The Deep's new buttons, drawn four times too large and reduced. Same weight as the others in Art/Tex."""
from PIL import Image,ImageDraw
import os
O=os.path.dirname(os.path.abspath(__file__))+'/../../../Assets/Lumivore/Art/Tex/'; S=1024
def new(): i=Image.new('L',(S,S),0); return i,ImageDraw.Draw(i)
def out(n,i): a=i.resize((256,256),Image.LANCZOS); w=Image.new('L',(256,256),255); Image.merge('RGBA',(w,w,w,a)).save(O+n+'.png')
def line(d,p,w): d.line(p,255,w,'curve'); [d.ellipse((x-w/2,y-w/2,x+w/2,y+w/2),255) for x,y in(p[0],p[-1])]
i,d=new(); d.rounded_rectangle((96,280,928,828),110,255); d.polygon([(330,300),(400,180),(624,180),(694,300)],255); d.rounded_rectangle((388,172,636,260),40,255); d.ellipse((318,362,706,750),0); d.ellipse((392,436,632,676),255); d.ellipse((790,360,860,430),0); out('ic_camera',i)
i,d=new(); w=84   # four corners and a dot: what the lens is looking at
for sx,sy in((1,1),(-1,1),(1,-1),(-1,-1)): c=lambda x,y:(512+sx*x,512+sy*y); line(d,[c(372,170),c(372,372),c(170,372)],w)
d.ellipse((402,402,622,622),255); out('ic_swap',i)
i,d=new(); d.rounded_rectangle((210,120,814,904),70,255); [d.rounded_rectangle((318,y,706 if k<3 else 560,y+56),28,0) for k,y in enumerate((278,410,542,674))]; out('ic_page',i)
i,d=new(); d.rounded_rectangle((180,236,844,320),42,255); d.rounded_rectangle((398,132,626,230),40,255); d.rounded_rectangle((446,186,578,240),20,0); d.polygon([(246,372),(778,372),(726,868),(298,868)],255); d.rounded_rectangle((286,800,738,904),60,255); [d.rounded_rectangle((x,452,x+60,776),30,0) for x in(388,482,576)]; out('ic_trash',i)
i,d=new(); line(d,[(196,540),(428,764),(836,300)],128); out('ic_check',i)
