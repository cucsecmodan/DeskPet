"""Local foreground extraction. Original files are read only."""
import os
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageOps, ImageFilter, ImageDraw

def silhouette(mask, im):
    # Bridge fine outline gaps, discard detached decorations, fill enclosed holes.
    gray = np.asarray(im.convert("L").resize((320,320)))
    ink = (gray < 124) & (mask > .02)
    binary = Image.fromarray(((mask > .29) | ink).astype("uint8")*255)
    binary = binary.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))
    pixels = binary.load()
    best, area = None, 0
    for y in range(320):
        for x in range(320):
            if pixels[x,y] != 255:
                continue
            ImageDraw.floodfill(binary,(x,y),128)
            region = np.asarray(binary)==128
            count = region.sum()
            if count > area:
                best, area = region, count
            ImageDraw.floodfill(binary,(x,y),0)
    if area < 250 or area > 102000:
        raise ValueError("no distinct foreground")
    outline = ImageOps.expand(Image.fromarray(best.astype("uint8")*255),1)
    ImageDraw.floodfill(outline,(0,0),128)
    return Image.fromarray((np.asarray(outline)[1:-1,1:-1]!=128).astype("uint8")*255)

def extract(source, target):
    with Image.open(source) as raw:
        if raw.width * raw.height > 32000000:
            raise ValueError("image too large")
        im = ImageOps.exif_transpose(raw).convert("RGBA")
    im.thumbnail((1024, 1024), Image.Resampling.LANCZOS)
    alpha = im.getchannel("A")
    if alpha.histogram()[0] < im.width * im.height * .01:
        import onnxruntime as ort
        opts = ort.SessionOptions()
        opts.intra_op_num_threads = 3
        model = Path(sys.executable if getattr(sys, "frozen", False) else __file__).parent
        path = model.parent / "u2netp.onnx" if getattr(sys,"frozen",False) else model.parents[1] / "bin/u2netp.onnx"
        session = ort.InferenceSession(str(path), opts, providers=["CPUExecutionProvider"])
        pixels = np.asarray(im.convert("RGB").resize((320, 320)), dtype=np.float32)
        pixels /= max(float(pixels.max()), 1)
        pixels = (pixels - [.485, .456, .406]) / [.229, .224, .225]
        tensor = pixels.transpose(2, 0, 1)[None].astype("float32")
        mask = session.run(None, {session.get_inputs()[0].name: tensor})[0][0, 0]
        if np.ptp(mask) < .05:
            raise ValueError("no clear subject")
        mask = (mask-mask.min()) / np.ptp(mask)
        matte = silhouette(mask, im).resize(im.size, Image.Resampling.LANCZOS)
        matte = matte.filter(ImageFilter.GaussianBlur(.65))
        im.putalpha(Image.fromarray(np.minimum(np.asarray(matte), np.asarray(alpha))))
    box = im.getchannel("A").point(lambda p: 255 if p > 25 else 0).getbbox()
    if not box or im.getchannel("A").histogram()[255] < im.width*im.height*.002:
        raise ValueError("empty subject")
    im = ImageOps.expand(im.crop(box), border=3, fill=(0,0,0,0))
    temp = target + ".tmp"
    im.save(temp, format="PNG")
    os.replace(temp, target)

if __name__ == "__main__":
    extract(*sys.argv[1:])
