import sys
from PIL import Image,ImageFilter,ImageChops,ImageEnhance
i,o=sys.argv[1:3]; im=Image.open(i).convert('RGB'); w=im.width
hi=im.point([0 if v<150 else int((v-150)*2.0) if (v-150)*2<255 else 255 for v in range(256)]*3)
for r,k in((.004,.5),(.014,.45),(.045,.35)): im=ImageChops.screen(im,ImageEnhance.Brightness(hi.filter(ImageFilter.GaussianBlur(w*r))).enhance(k))
im.save(o,quality=92)
