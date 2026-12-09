# Turns a Procreate export back into the game file.
# usage: python finish.py Moss_Top_1.png   (the name must match a piece, size comes from it)
import sys,os
from PIL import Image
SIZES={"Moss_Top_1":(64,10),"Moss_Top_2":(64,10),"Moss_Top_3":(64,10),"Vine_Thick":(8,32),"Vine_End":(8,8),"Wall_Moss":(8,32)}
COLS=[(0x4b,0x69,0x2f),(0x64,0x8b,0x40),(0x7a,0xa1,0x57)]
src=sys.argv[1];name=os.path.basename(src).split("_canvas")[0].rsplit(".",1)[0]
w,h=SIZES[name];im=Image.open(src).convert("RGBA");k=im.width//w
out=Image.new("RGBA",(w,h),(0,0,0,0))
for y in range(h):
    for x in range(w):
        r,g,b,a=im.getpixel((x*k+k//2,y*k+k//2))
        if a<128:continue
        c=min(COLS,key=lambda c:(c[0]-r)**2+(c[1]-g)**2+(c[2]-b)**2);out.putpixel((x,y),c+(255,))
dst=os.path.join(os.path.dirname(os.path.abspath(__file__)),"..","Assets","_Project","Art","Greening",name+".png")
out.save(dst);print("wrote",os.path.normpath(dst))
