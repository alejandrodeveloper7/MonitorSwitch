"""Makes the icon of the app. Needs Pillow. It leaves MonitorSwitch.ico in the current folder; the app uses the one in src/."""
from PIL import Image, ImageDraw
S=1024
im=Image.new("RGBA",(S,S),(0,0,0,0)); d=ImageDraw.Draw(im)
d.rounded_rectangle([40,40,S-40,S-40],radius=200,fill=(30,33,40,255))
def mon(x0,y0,x1,y1,col,stand=True):
    d.rounded_rectangle([x0,y0,x1,y1],radius=40,fill=col)
    d.rounded_rectangle([x0+34,y0+34,x1-34,y1-34],radius=16,fill=(24,26,31,255))
    if stand:
        cx=(x0+x1)//2; d.rectangle([cx-30,y1,cx+30,y1+70],fill=col); d.rounded_rectangle([cx-110,y1+60,cx+110,y1+100],radius=20,fill=col)
mon(150,520,450,740,(120,200,140,255))
mon(380,350,880,680,(88,166,255,255))

im.save("big.png")
im.save("MonitorSwitch.ico",sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
