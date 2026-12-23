import numpy as np
from scipy.ndimage import gaussian_filter, map_coordinates
from PIL import Image
rng=np.random.default_rng(7)
def vol(s): 
    v=gaussian_filter(rng.standard_normal((48,48,48)),s,mode='wrap'); return (v-v.mean())/v.std()
A,B,C=vol(4.2),vol(2.2),vol(1.2)
def smp(V,x,y,z): return map_coordinates(V,[x%48,y%48,z%48],order=1,mode='grid-wrap')
S,COL,ROW=256,8,4; N=COL*ROW
out=np.zeros((S*ROW,S*COL,4),np.float32)
yy,xx=np.mgrid[0:S,0:S]; u=(xx+.5)/S*2-1; v=1-(yy+.5)/S
for f in range(N):
    t=f/(N-1); life=t*30
    w=smp(A,u*9+5,v*11-life*1.25,np.full_like(u,life*.35))*.13*(v*1.6+.15)+smp(B,u*11,v*13-life*1.9,np.full_like(u,life*.5+9))*.055*(v*1.7+.1)
    x=u+w
    rise=0.55+0.42*np.sin(np.pi*min(1,t*1.15+.12))
    h=v/rise
    width=.40*np.clip(1-h,0,1)**.75*np.clip(h*7+.35,0,1)**.5
    d=1-np.abs(x)/np.maximum(width,1e-3)
    d=np.where(h<1,d,-1)
    er=smp(B,u*13+20,v*12-life*2.2,np.full_like(u,life*.6))*.34+smp(C,u*17,v*15-life*2.6,np.full_like(u,life*.7))*.20
    heat=np.clip(d*1.25+er*(.35+h*1.2)-h*.35-max(0,t-.45)*2.3+.10,0,1)
    a=np.clip(heat*2.4,0,1)**1.25
    r=np.clip(.55+heat*1.6,0,1); g=np.clip(heat*1.15-.02,0,1)**1.25*.9; b=np.clip(heat-.55,0,1)**1.5*1.1
    edge=np.clip(np.minimum(np.minimum(v,1-v),1-np.abs(u))*14,0,1)
    r0,c0=f//COL,f%COL
    out[r0*S:(r0+1)*S,c0*S:(c0+1)*S]=np.stack([r,g,b,a*edge],-1)
Image.fromarray((out*255).astype('uint8'),'RGBA').save('Assets/Yanki/Art/Ui/fx_flame.png')
bg=Image.new('RGB',(S*COL,S*ROW),(12,16,28)); im=Image.open('Assets/Yanki/Art/Ui/fx_flame.png'); bg.paste(im,(0,0),im); bg.resize((1400,700)).save('TestOutput/flame.jpg')
