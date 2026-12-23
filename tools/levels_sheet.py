from PIL import Image
n=[f"v{i}" for i in range(10)]+["varena"]; box=(440,85,860,325); w,h=(box[2]-box[0])*2*4//5,(box[3]-box[1])*2*4//5
sh=Image.new("RGB",(w*3,h*4))
for i,x in enumerate(n): sh.paste(Image.open(f"shots/shot_{x}.png").convert("RGB").crop(box).resize((w,h),Image.LANCZOS),((i%3)*w,(i//3)*h))
sh.save("shots/levels.png")
