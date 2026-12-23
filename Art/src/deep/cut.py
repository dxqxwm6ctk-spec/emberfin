"""Cuts the guided film into the preview video, by the scene names in film.txt. python cut.py FILM_DIR OUT.mp4"""
import subprocess,sys,re
D,O=sys.argv[1:3]; N={}
for l in open(D+'/film.txt',encoding='utf-8'):
    m=re.match(r'([\d.]+)s (.+)',l.strip())
    if m: N.setdefault(m[2],float(m[1]))
W=[('start',-2.4,2.2),('start',.3,5.4),('turtle',.5,6.5),('blue whale',.3,7),('eating',.4,7),('manta',1,8),('iron ship',.4,7),('visitors',2.5,9.2),('faces',.4,10),('garden',1,15.5),('squid Turn',-1.5,4),('squid Flee',-3.6,1.7),('trench',.4,4.6),('bell',.4,5),('city',.4,5.6),('shark',2.5,10),('answer',.4,7),('book',1.2,7)]
S=[(max(0,N[n]+a),N[n]+b) for n,a,b in W if n in N]; f=''; print([n for n,_,_ in W if n not in N],round(sum(b-a for a,b in S)),'s')
for i,(a,b) in enumerate(S):
    d=b-a; f+=f"[0:v]trim={a}:{b},setpts=PTS-STARTPTS,fade=t=in:st=0:d=0.2,fade=t=out:st={d-.2:.2f}:d=0.2[v{i}];[1:a]atrim={a}:{b},asetpts=PTS-STARTPTS,afade=t=in:st=0:d=0.25,afade=t=out:st={d-.3:.2f}:d=0.3[a{i}];"
f+=''.join(f'[v{i}][a{i}]' for i in range(len(S)))+f'concat=n={len(S)}:v=1:a=1[v][x];[x]loudnorm=I=-16:TP=-1.5:LRA=11[a]'
subprocess.run(['ffmpeg','-y','-loglevel','error','-i',D+'/video.mp4','-f','f32le','-ar','48000','-ac','2','-i',D+'/audio.f32','-filter_complex',f,'-map','[v]','-map','[a]','-c:v','libx264','-threads','3','-preset','medium','-crf','21','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k','-ar','48000','-movflags','+faststart',O],check=True)
