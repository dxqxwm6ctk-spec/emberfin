import sys,glob; from PIL import Image
out,cols=sys.argv[1],int(sys.argv[2]); fs=[f for a in sys.argv[3:] for f in sorted(glob.glob(a))]; w=1600//cols; h=int(w*740/1600)
s=Image.new('RGB',(cols*w,-(-len(fs)//cols)*h))
for i,f in enumerate(fs): s.paste(Image.open(f).convert('RGB').resize((w,h),Image.LANCZOS),(i%cols*w,i//cols*h))
s.save(out); print([f.split('/')[-1].split('\\')[-1] for f in fs])
