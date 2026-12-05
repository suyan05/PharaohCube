# 마아트의 깃털 (엔딩 소품) 16x33 픽셀 -> Assets/Resources/Ending/End_Feather.png
# Figma 파일 "PharaohCube - 마아트의 깃털 (엔딩 소품)"과 같은 그림. epilogue_props.py의 예전 깃털(10x22)보다 이것을 씀
# 실행: python Tools/AnubisArt/maat_feather.py (뒤에 epilogue_props.py를 다시 돌리면 예전 깃털로 덮이니 주의)
from PIL import Image
P = {
 '.': (0,0,0,0),
 'o': (86, 64, 40,255),    # 테두리
 'w': (252,249,240,255),   # 흰 깃
 'c': (230,224,206,255),   # 크림 그늘
 's': (190,182,164,255),   # 깃 결 (회색 사선)
 'q': (222,178, 80,255),   # 금 깃대
 'Q': (158,112, 38,255),   # 깃대 그늘
 'b': ( 50, 92,168,255),   # 청금석
 'g': (244,206, 96,255),   # 금
}
# 마아트 깃털 상형문자처럼: 곧게 서 있다가 끝이 오른쪽으로 꺾여 내려옴 + 사선 깃 결
G = [
"......oooo......",
".....owwwwoo....",
"....owwccwwwo...",
"....owcooowcwo..",
"....owco..oocwo.",
"....owwo....owo.",
"....owwo.....o..",
"...owwwwo.......",
"...oswwqo.......",
"...owwsqco......",
"..owwswqco......",
"..owswwqso......",
"..owwwsqco......",
"..owwswqso......",
"..owswwqcso.....",
"..owwwsqcso.....",
"..owwswqsco.....",
"..owswwqcso.....",
"..owwwsqcso.....",
"..owwswqsco.....",
"..owswwqcso.....",
"...owwsqcso.....",
"...owswqsco.....",
"...oswwqcso.....",
"....owwqco......",
"....owwqso......",
".....owqo.......",
".....oQqo.......",
".....ogqo.......",
".....obbo.......",
".....ogqo.......",
"......oQo.......",
".......o........",
]
h=len(G); w=max(len(r) for r in G)
im=Image.new('RGBA',(w,h))
for y,row in enumerate(G):
    for x,ch in enumerate(row.ljust(w,'.')): im.putpixel((x,y),P[ch])
import os
out=os.path.join(os.path.dirname(os.path.abspath(__file__)),"..","..","Assets","Resources","Ending","End_Feather.png")
im.save(out); print("saved", out)
print(w,h)
