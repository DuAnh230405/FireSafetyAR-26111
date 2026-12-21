from PIL import Image, ImageDraw, ImageFont
import math
F="/usr/share/fonts/truetype/dejavu/"
def font(b,s): return ImageFont.truetype(F+("DejaVuSans-Bold.ttf" if b else "DejaVuSans.ttf"), s)
S=2  # supersample
W,H=1024*S,1024*S
im=Image.new("RGB",(W,H),(245,245,240)); d=ImageDraw.Draw(im)
RED=(196,24,28); BLK=(25,25,25)
def ctext(y,t,f,fill):
    w=d.textlength(t,font=f); d.text(((W-w)/2,y),t,font=f,fill=fill)
d.rectangle([0,0,W,170*S],fill=RED)
ctext(30*S,"BÌNH CHỮA CHÁY",font(1,100*S),(255,255,255))
ctext(200*S,"BỘT ABC",font(1,150*S),BLK)
ctext(370*S,"4 kg  ·  MFZL4",font(0,64*S),BLK)
# fire classes
cls=[("A","Chất rắn",(30,120,60)),("B","Xăng dầu",(200,40,40)),("C","Khí gas",(30,80,170))]
bw=230*S; gap=40*S; x0=(W-3*bw-2*gap)//2; y0=470*S
for i,(L,t,c) in enumerate(cls):
    x=x0+i*(bw+gap)
    d.rounded_rectangle([x,y0,x+bw,y0+130*S],radius=18*S,fill=c)
    f=font(1,80*S); w=d.textlength(L,font=f); d.text((x+(bw-w)/2,y0+8*S),L,font=f,fill=(255,255,255))
    f=font(0,30*S); w=d.textlength(t,font=f); d.text((x+(bw-w)/2,y0+92*S),t,font=f,fill=(255,255,255))
# PASS steps
d.line([60*S,640*S,W-60*S,640*S],fill=RED,width=4*S)
ctext(652*S,"CÁCH SỬ DỤNG",font(1,44*S),RED)
steps=["RÚT CHỐT","HƯỚNG VÒI\nVÀO GỐC LỬA","BÓP CÒ","QUÉT\nQUA LẠI"]
sw=(W-120*S)//4; y1=720*S
for i,t in enumerate(steps):
    x=60*S+i*sw; cx=x+sw//2
    d.ellipse([cx-42*S,y1,cx+42*S,y1+84*S],fill=RED)
    f=font(1,56*S); n=str(i+1); w=d.textlength(n,font=f); d.text((cx-w/2,y1+8*S),n,font=f,fill=(255,255,255))
    f=font(1,30*S)
    for j,line in enumerate(t.split("\n")):
        w=d.textlength(line,font=f); d.text((cx-w/2,y1+100*S+j*36*S),line,font=f,fill=BLK)
ctext(960*S,"Đứng cách đám cháy 1,5 – 2 m · Phun hiệu quả khoảng 9 giây",font(0,28*S),(70,70,70))
im.resize((1024,1024),Image.LANCZOS).save("tex/label.png")

# gauge face
S=4; N=256*S; g=Image.new("RGB",(N,N),(30,30,30)); d=ImageDraw.Draw(g)
c=N/2; R=N*0.46
d.ellipse([c-R,c-R,c+R,c+R],fill=(250,250,248))
def arc(a0,a1,col,r0,r1):
    for a in range(int(a0*10),int(a1*10)):
        t=math.radians(a/10)
        for rr in range(int(r0),int(r1)):
            pass
    d.arc([c-r1,c-r1,c+r1,c+r1],start=a0,end=a1,fill=col,width=int(r1-r0))
# angles in PIL: 0 = east, clockwise. dial from 135 to 405
arc(135,180,(210,40,40),R*0.62,R*0.84)
arc(180,330,(40,160,70),R*0.62,R*0.84)
arc(330,405,(210,40,40),R*0.62,R*0.84)
for k in range(0,11):
    a=math.radians(135+k*27); r0=R*0.84; r1=R*0.95
    d.line([c+r0*math.cos(a),c+r0*math.sin(a),c+r1*math.cos(a),c+r1*math.sin(a)],fill=(20,20,20),width=3*S)
f=ImageFont.truetype(F+"DejaVuSans-Bold.ttf",22*S)
for txt,ang in (("0",135),("15",405)):
    a=math.radians(ang); r=R*0.48; w=d.textlength(txt,font=f)
    d.text((c+r*math.cos(a)-w/2,c+r*math.sin(a)-12*S),txt,font=f,fill=(20,20,20))
f=ImageFont.truetype(F+"DejaVuSans.ttf",18*S); w=d.textlength("bar",font=f); d.text((c-w/2,c+R*0.35),"bar",font=f,fill=(60,60,60))
a=math.radians(255)
d.line([c,c,c+R*0.78*math.cos(a),c+R*0.78*math.sin(a)],fill=(15,15,15),width=6*S)
d.ellipse([c-10*S,c-10*S,c+10*S,c+10*S],fill=(15,15,15))
g.resize((256,256),Image.LANCZOS).save("tex/gauge.png")
print("ok")
