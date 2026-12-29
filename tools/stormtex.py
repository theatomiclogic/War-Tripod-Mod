"""storm textures, made from noise and random walks: tileable cloud noise and the ground cracks (coarse pixels, trilinear in game)"""
import numpy as np
from PIL import Image,ImageDraw
A='UnityProject/Assets/Tripod/Art/'; R=np.random.default_rng(5); N=256; y=np.zeros((N,N)); f=np.hypot(*np.meshgrid(np.fft.fftfreq(N)*N,np.fft.fftfreq(N)*N))
F=np.fft.fft2(R.normal(size=(N,N)))/np.maximum(f,2.2)**1.75; F[0,0]=0; y=np.fft.ifft2(F).real; q=np.argsort(np.argsort(y.ravel())).reshape(N,N)/N/N; b=1-np.abs(q*2-1); y=.6*q+.4*b*q**.5; y=(y-y.min())/(y.max()-y.min())
Image.fromarray((np.dstack([y]*3)*255).astype(np.uint8)).save(A+'FX_Storm.png')
im=Image.new('L',(256,256)); d=ImageDraw.Draw(im)
def walk(x,y,a,L,w,v):
    while L>0 and w>.5:
        s=R.uniform(5,12); a+=R.normal()*.42; X,Y=x+np.cos(a)*s,y+np.sin(a)*s; d.line([x,y,X,Y],fill=int(v),width=max(1,round(w))); x,y=X,Y; L-=s; w*=.93; v=max(120,v*.97)
        if R.random()<.3: walk(x,y,a+R.choice([-1,1])*R.uniform(.5,1.1),L*.55,w*.7,v*.9)
for k in range(9): walk(128,128,k*2*np.pi/9+R.normal()*.15,R.uniform(85,120),6,255)
g=np.asarray(im,float); r=np.hypot(*np.meshgrid(np.arange(256)-127.5,np.arange(256)-127.5))/128; g=g*np.clip((1-r)*6,0,1); Image.fromarray(np.dstack([g]*3).astype(np.uint8)).save(A+'FX_Crack.png')
