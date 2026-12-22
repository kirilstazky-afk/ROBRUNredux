import os
import glob
import sys
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

PREFERRED = [
    "file_00000000802482468db58ebf3a78cf59.png",
    "logo.png",
    "icon.png",
    "app_icon.png",
    "logo.jpg",
    "icon.jpg"
]

EXCLUDED = {
    "original_atlas.png",
    "atlas.png",
    "file_00000000d29c8210b9c197b3c703fc28.png",
    "file_000000004334821082ee503f3f0b2e80.png"
}


def is_squareish(img):
    w, h = img.size
    if w < 64 or h < 64:
        return False
    ratio = w / float(h)
    return 0.75 <= ratio <= 1.33


def find_logo_source():
    for name in PREFERRED:
        p = os.path.join(ROOT, name)
        if os.path.isfile(p):
            return p

    candidates = []
    for p in sorted(glob.glob(os.path.join(ROOT, "file_*.png"))):
        if os.path.basename(p).lower() in EXCLUDED:
            continue
        try:
            im = Image.open(p)
            if is_squareish(im):
                candidates.append(p)
        except Exception:
            pass

    if candidates:
        candidates.sort(key=os.path.getmtime, reverse=True)
        return candidates[0]

    return ""


def make_fallback_logo(size=512):
    img = Image.new("RGBA", (size, size), (8, 10, 18, 255))
    d = ImageDraw.Draw(img)
    d.rectangle([8, 8, size - 9, size - 9], outline=(47, 128, 237, 255), width=6)
    d.rectangle([90, 250, size - 90, 320], fill=(255, 255, 255, 255))
    d.rectangle([90, 340, size - 90, 410], fill=(220, 38, 38, 255))
    return img


def main():
    src = find_logo_source()
    if src:
        print("Using logo source:", src)
        img = Image.open(src).convert("RGBA")
    else:
        print("Logo not found - generating fallback icon")
        img = make_fallback_logo(512)

    w, h = img.size
    side = min(w, h)
    left = (w - side) // 2
    top = (h - side) // 2
    img = img.crop((left, top, left + side, top + side))

    logo512 = img.resize((512, 512), Image.LANCZOS)
    logo_path = os.path.join(ROOT, "logo.png")
    logo512.save(logo_path, format="PNG")

    sizes = [256, 128, 64, 48, 32, 24, 16]
    ico_images = [img.resize((s, s), Image.LANCZOS) for s in sizes]
    ico_path = os.path.join(ROOT, "app.ico")
    ico_images[0].save(
        ico_path,
        format="ICO",
        sizes=[(s, s) for s in sizes],
        append_images=ico_images[1:]
    )
    print("Saved:", ico_path, "and", logo_path)


if __name__ == "__main__":
    main()
