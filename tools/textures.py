"""the supplied model has plain material colours (its two loose jpegs are not used by it): the same values as colour patches (linear -> sRGB)"""
import numpy as np
from PIL import Image
A='UnityProject/Assets/Tripod/Art/'; s=lambda v:np.where(np.array(v)<=.0031308,np.array(v)*12.92,1.055*np.array(v,float)**(1/2.4)-.055)
def sheet(name,cells): Image.fromarray(np.concatenate([np.full((64,64,len(c)),np.round(np.clip(c,0,1)*255),np.uint8) for c in cells],1)).save(A+name+'.png'); print(name,[[round(float(x),2) for x in c] for c in cells])
COL=[(.135,.135,.135),(.208,.208,.208),(.242,.237,.237),(1,.938,.688),(.74,.897,1),(1,1,1),(.5,.789,.979),(.135,.135,.135)]   # materials 0.., 2.., 11.., 6, 9, 10, 24
sheet('Tripod_Top',[s(c) for c in COL])
sheet('Tripod_Top_Glow',[s(c) if i in(3,4,5,6) else (0,0,0) for i,c in enumerate(COL)])                      # its lamp-coloured pieces shine in their own colour
sheet('Tripod_Top_Metal',[[1,1,1,0]]*8)                                                                      # metallic 1, roughness 1 as in the file
