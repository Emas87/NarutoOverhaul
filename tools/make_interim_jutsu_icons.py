# Interim inventory icons for the Phase 1 Ninjutsu pack, built from the mod's own existing sprites
# plus simple drawn shapes, because no image generator was reachable (2026-11-21). Replace with
# Gemini art when the browser pipeline is back.
from PIL import Image, ImageDraw
J='Content/Items/Weapons/Jutsu/'
def frame(path,n,i):
    im=Image.open(path).convert('RGBA'); fh=im.height//n
    f=im.crop((0,i*fh,im.width,(i+1)*fh)); return f.crop(f.getbbox())
def fit(img,size):
    s=min(size/img.width,size/img.height)
    return img.resize((max(1,round(img.width*s)),max(1,round(img.height*s))),Image.NEAREST)
def center(canvas,img,dx=0,dy=0):
    canvas.alpha_composite(img,((canvas.width-img.width)//2+dx,(canvas.height-img.height)//2+dy))
def outline(img,col=(20,16,24,255)):
    # 1px dark outline around opaque pixels, Terraria item style
    out=Image.new('RGBA',img.size,(0,0,0,0)); src=img.load(); o=out.load()
    w,h=img.size
    for y in range(h):
        for x in range(w):
            if src[x,y][3]>40: continue
            if any(0<=x+a<w and 0<=y+b<h and src[x+a,y+b][3]>40 for a,b in((1,0),(-1,0),(0,1),(0,-1))): o[x,y]=col
    out.alpha_composite(img); return out
def poly(size,pts,fill,shade=None):
    im=Image.new('RGBA',(size,size),(0,0,0,0)); d=ImageDraw.Draw(im); d.polygon(pts,fill=fill)
    return im
B='Content/Projectiles/Bursts/'

# Mystical Palm: green healing glow
c=Image.new('RGBA',(30,30)); center(c,fit(frame(B+'HealingBurstProjectile.png',5,2),26)); outline(c).save(J+'MysticalPalmItem.png')

# Hidden Mist: two overlapping smoke clouds
c=Image.new('RGBA',(30,30)); cl=frame(B+'SmokeBurstProjectile.png',5,2)
center(c,fit(cl,18),-5,3); center(c,fit(cl,22),4,-2); outline(c).save(J+'HiddenMistItem.png')

# Mud Wall: a 2x3 stack of mud blocks rising out of an earth burst
c=Image.new('RGBA',(30,30)); center(c,fit(frame(B+'EarthBurstProjectile.png',5,2),28),0,9)
d=ImageDraw.Draw(c)
# Brick bond (middle row offset by half a block) and a lumpy top edge so it reads as packed mud,
# not a tiled grid.
rows=[[(6,13),(14,21)],[(6,9),(10,17),(18,21)],[(6,13),(14,21)]]
for r,blocks in enumerate(rows):
    y0=4+r*7
    for x0,x1 in blocks:
        d.rectangle((x0,y0,x1,y0+6),fill=(96,64,48,255))
        d.line((x0,y0,x1,y0),fill=(134,94,68,255)); d.line((x0,y0+6,x1,y0+6),fill=(62,40,30,255)); d.line((x1,y0,x1,y0+6),fill=(62,40,30,255))
for x,h in [(7,2),(10,1),(13,3),(17,1),(20,2)]:
    d.rectangle((x,4-h,x+1,3),fill=(96,64,48,255))
outline(c).save(J+'MudWallItem.png')

# Water Shark Bomb: the water dragon's horizontal swimming pose, small, plus a splash
c=Image.new('RGBA',(32,32)); center(c,fit(frame(B+'WaterBurstProjectile.png',5,2),20),4,8)
center(c,fit(frame('Content/Projectiles/WaterDragonProjectile.png',6,4),30),0,-3); outline(c).save(J+'WaterSharkBombItem.png')

# Rasenshuriken: Rasengan core with four white wind blades
c=Image.new('RGBA',(40,40)); d=ImageDraw.Draw(c)
for pts in [((20,2),(24,16),(20,20),(16,16)),((38,20),(24,24),(20,20),(24,16)),((20,38),(16,24),(20,20),(24,24)),((2,20),(16,16),(20,20),(16,24))]:
    d.polygon(pts,fill=(232,246,255,255))
for pts in [((20,4),(22,16),(20,20)),((36,20),(24,22),(20,20)),((20,36),(18,24),(20,20)),((4,20),(16,18),(20,20))]:
    d.polygon(pts,fill=(170,214,240,255))
center(c,fit(frame('Content/Projectiles/RasenganProjectile.png',9,5),18)); outline(c).save(J+'RasenshurikenItem.png')

# Deep Forest: three living-wood spikes with leaves
c=Image.new('RGBA',(34,34)); d=ImageDraw.Draw(c)
for x,h,w in [(7,20,8),(17,30,10),(27,16,7)]:
    d.polygon([(x-w//2,32),(x,32-h),(x+w//2,32)],fill=(118,80,44,255))
    d.line([(x,32-h),(x+w//2,32)],fill=(78,50,28,255)); d.line([(x,32-h+3),(x,31)],fill=(150,108,62,255))
for px,py in [(9,18),(19,10),(14,22),(25,22),(21,16)]:
    d.rectangle((px,py,px+2,py+1),fill=(92,176,60,255))
d.rectangle((0,31,33,33),fill=(84,62,40,255))
outline(c).save(J+'DeepForestItem.png')

# Kirin: lightning bolt over an electric burst
c=Image.new('RGBA',(36,36)); center(c,fit(frame(B+'LightningBurstProjectile.png',4,2),30),0,6)
d=ImageDraw.Draw(c)
bolt=[(21,1),(11,17),(17,17),(12,34),(27,13),(20,13),(26,1)]
d.polygon(bolt,fill=(150,205,255,255)); d.line([(22,3),(14,16)],fill=(255,255,255,255)); d.line([(18,18),(14,30)],fill=(255,255,255,255))
outline(c).save(J+'KirinItem.png')
