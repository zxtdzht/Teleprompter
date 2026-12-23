"""Generate a simple 32x32 ICO (no third-party deps): blue tile with white text lines."""
import struct
from pathlib import Path

W = H = 32
BG = (0xF7, 0x8C, 0x4F, 0xFF)   # BGRA -> blue #4F8CF7
WHITE = (0xFF, 0xFF, 0xFF, 0xFF)

# pixel grid, bottom-up not needed if we build then flip
px = [[BG for _ in range(W)] for _ in range(H)]

# rounded corners: make corner pixels transparent (alpha 0)
for y in range(H):
    for x in range(W):
        cx = min(x, W - 1 - x)
        cy = min(y, H - 1 - y)
        if cx + cy < 3:
            px[y][x] = (0x00, 0x00, 0x00, 0x00)

# draw 3 white "text lines" centered
lines = [(9, 6, 23), (9, 15, 20), (9, 21, 23)]  # y, x0, x1
for y, x0, x1 in lines:
    for yy in range(y, y + 2):
        for x in range(x0, x1 + 1):
            px[yy][x] = WHITE

# XOR bitmap bottom-up, BGRA
xor = bytearray()
for y in range(H - 1, -1, -1):
    for x in range(W):
        b, g, r, a = px[y][x]
        xor += bytes((b, g, r, a))

# AND mask (1bpp), 32x32 => 4 bytes/row padded, bottom-up
and_mask = bytearray()
for y in range(H - 1, -1, -1):
    row = bytearray(4)
    for x in range(W):
        if px[y][x][3] == 0:
            row[x // 8] |= 0x80 >> (x % 8)
    and_mask += row

bmp_header = struct.pack(
    "<IiiHHIIiiII",
    40, W, H * 2, 1, 32, 0, len(xor) + len(and_mask), 0, 0, 0, 0
)
image = bmp_header + bytes(xor) + bytes(and_mask)

icondir = struct.pack("<HHH", 0, 1, 1)
entry = struct.pack(
    "<BBBBHHII", W, H, 0, 0, 1, 32, len(image), 6 + 16
)

out = Path(__file__).resolve().parents[1] / "Resources" / "app.ico"
out.parent.mkdir(parents=True, exist_ok=True)
out.write_bytes(icondir + entry + image)
print(f"wrote {out} ({len(icondir + entry + image)} bytes)")
