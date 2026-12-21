import os
import shutil
from PIL import Image

SRC = "logo_original.png"
FALLBACK = "classaide_icon.png"   # used once to create the untouched source

# Padding factors (bigger number = logo looks smaller inside the square)
PAD_ICON = 1.1     # .exe icon and in-app logo
PAD_WINDOW = 2.2   # window frame / title bar icon

# First run only: keep an untouched copy so later runs never shrink the logo
if not os.path.exists(SRC):
    shutil.copy(FALLBACK, SRC)
    print(f"Saved a backup of {FALLBACK} as {SRC}")


def make_square(img, pad):
    """Pad to a square without stretching, then resize to 512x512."""
    side = int(max(img.size) * pad)
    square = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    square.paste(img, ((side - img.width) // 2, (side - img.height) // 2))
    return square.resize((512, 512), Image.LANCZOS)


img = Image.open(SRC).convert("RGBA")

# trim empty/transparent margins
bbox = img.getbbox()
if bbox:
    img = img.crop(bbox)

# 1) .exe icon + in-app logo
icon = make_square(img, PAD_ICON)
icon.save("classaide_icon.png")
icon.save("classaide_icon.ico",
          sizes=[(16, 16), (24, 24), (32, 32), (48, 48),
                 (64, 64), (128, 128), (256, 256)])

# 2) window frame (title bar) icon, same logo with more empty margin
make_square(img, PAD_WINDOW).save("classaide_window_icon.png")

print("Done: classaide_icon.png, classaide_icon.ico, classaide_window_icon.png")