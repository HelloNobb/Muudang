# 대기 손님의 뒷모습 한 장(A의 원화)에서 대기 동작 프레임을 만든다. 새로 그리지 않고 부위를 1픽셀씩 옮긴다.
# 사용: queue_back.py 출력폴더 uncle=뒷모습.png ajumma=뒷모습.png client=뒷모습.png
import sys,pathlib
import numpy as np
from PIL import Image
O=pathlib.Path(sys.argv[1]); O.mkdir(exist_ok=True)
def shift(a,rows,cols,dx,dy): # 지정한 영역만 옮긴다. 원래 자리는 비운다. 그림 둘레에 여백이 있어 말려 들어오지 않는다.
    m=np.zeros(a.shape[:2],bool); m[rows,cols]=True; m&=a[...,3]>0
    part=np.where(m[...,None],a,0); moved=np.roll(np.roll(part,dy,0),dx,1); out=np.where(m[...,None],0,a); out[moved[...,3]>0]=moved[moved[...,3]>0]; return out
for spec in sys.argv[2:]:
    who,path=spec.split('='); src=Image.open(path).convert('RGBA'); a=np.zeros((48,32,4),'uint8'); im=np.asarray(src)
    a[48-im.shape[0]:,(32-im.shape[1])//2:(32-im.shape[1])//2+im.shape[1]]=im[-48:] if im.shape[0]>48 else im # 발끝을 아래에 맞춘다
    ys,xs=np.nonzero(a[...,3]); top,bot,cx=ys.min(),ys.max()+1,(xs.min()+xs.max()+1)//2; neck=top+round((bot-top)*0.5); feet=bot-5; W=slice(0,32)
    head=lambda dx,dy: shift(a,slice(top,neck),W,dx,dy)
    body=lambda dx: shift(a,slice(top,feet),W,dx,0)
    tap=lambda b: shift(b,slice(feet,bot),slice(cx,32),0,-1)
    F={'idle':a,'blink':shift(a,slice(top,neck+4),W,0,1),'look_l':head(-1,0),'look_r':head(1,0),'back':a,'happy':body(-1)}
    if who=='uncle': F.update(smoke_hold=head(1,0),smoke_puff=head(1,1),smoke_exhale=head(1,-1) if top>0 else head(1,0),tap_up=tap(a),tap_down=a)
    if who=='ajumma': F.update(cross=body(-1),cross_tap=tap(body(-1)),cross_annoyed=shift(body(-1),slice(top,neck),W,-1,0),fan_1=body(1),fan_2=a,glasses=head(1,1))
    if who=='client': F.update(phone=head(0,1))
    for n,f in F.items(): Image.fromarray(f).save(O/f'{who}_{n}.png',optimize=True)
    print(who,len(F),'장')
