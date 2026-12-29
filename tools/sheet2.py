from PIL import Image,ImageDraw
import glob,os,sys
f=sorted(glob.glob(f'renders/{sys.argv[1]}/*.jpg')); c=int(sys.argv[2]); w=1920//c; h=w*520//760; S=Image.new('RGB',(c*w,-(-len(f)//c)*h))
for i,p in enumerate(f): S.paste(Image.open(p).resize((w-4,h-4)),(i%c*w,i//c*h)); ImageDraw.Draw(S).text((i%c*w+6,i//c*h+4),os.path.basename(p)[:-4],fill=(255,255,0))
S.save(f'renders/{sys.argv[1]}_sheet.jpg'); print(len(f),'pictures')
