"""calm.py [--rest N] [--need GB] [--limit SECONDS] PROGRAM ARGS... : runs one program on three of the cool cores, at the lowest priority, only when there is memory to spare, then lets the machine rest."""
import sys,os,subprocess,ctypes,time
a=sys.argv[1:]; rest,need,limit=60,3.0,None
while a[0] in('--rest','--need','--limit'):
    if a[0]=='--rest': rest=int(a[1])
    elif a[0]=='--need': need=float(a[1])
    else: limit=float(a[1])
    a=a[2:]
k=ctypes.windll.kernel32
class M(ctypes.Structure): _fields_=[('n',ctypes.c_ulong),('load',ctypes.c_ulong)]+[(x,ctypes.c_ulonglong) for x in('total','free','pt','pf','vt','vf','ve')]
def free(): m=M(); m.n=ctypes.sizeof(M); k.GlobalMemoryStatusEx(ctypes.byref(m)); return m.free/2**30
t=time.time()
while free()<need:
    if time.time()-t>900: print(f'calm: only {free():.1f} GB of memory free, not started',flush=True); sys.exit(75)
    time.sleep(15)
k.GetCurrentProcess.restype=ctypes.c_void_p; k.SetProcessAffinityMask(ctypes.c_void_p(k.GetCurrentProcess()),ctypes.c_size_t(0x38000))
if os.path.isfile(a[0]): a[0]=os.path.abspath(a[0])
try: r=subprocess.call(a,creationflags=0x40,timeout=limit)
except subprocess.TimeoutExpired: r=124; print('calm: stopped at the time limit',flush=True)
time.sleep(rest); sys.exit(r)
