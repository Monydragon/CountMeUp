from __future__ import annotations

from dataclasses import dataclass
from pathlib import Path
from typing import Iterable

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont


ROOT = Path(__file__).resolve().parents[1]
OUTPUT_DIR = ROOT / "promotional" / "feature-shots-v1"
LOGO_PATH = ROOT / "promotional" / "CountMeUpLogo.png"

PIXEL_FONT = Path(r"C:\Windows\Fonts\consolab.ttf")
PIXEL_FONT_REGULAR = Path(r"C:\Windows\Fonts\consola.ttf")
HAND_FONT = Path(r"C:\Windows\Fonts\segoepr.ttf")
HAND_FONT_BOLD = Path(r"C:\Windows\Fonts\segoeprb.ttf")
UI_FONT = Path(r"C:\Windows\Fonts\segoeui.ttf")

CANVAS_SIZE = (1920, 1080)

AQUA = (90, 206, 232, 255)
SKY = (118, 164, 255, 255)
LEMON = (255, 211, 100, 255)
LIME = (163, 222, 112, 255)
PINK = (246, 133, 181, 255)
PEACH = (255, 164, 126, 255)
INK = (40, 61, 88, 255)
PAPER = (250, 245, 242, 245)
LIGHT_BG = (238, 244, 239, 255)
DARK_BG = (18, 29, 27, 255)


@dataclass(frozen=True)
class HighlightRect:
    left: int
    top: int
    width: int
    height: int
    color: tuple[int, int, int, int]
    width_px: int = 5


@dataclass(frozen=True)
class CardSpec:
    path: str
    bounds: tuple[int, int, int, int]
    label: str
    label_color: tuple[int, int, int, int]
    highlights: tuple[HighlightRect, ...] = ()
    rotate: float = 0
    dim: float = 0.0


@dataclass(frozen=True)
class PromoSpec:
    filename: str
    eyebrow: str
    title: str
    body: str
    accent: tuple[int, int, int, int]
    backdrop: tuple[int, int, int, int]
    primary: CardSpec
    secondary: CardSpec
    bubble_bounds: tuple[int, int, int, int]


def font(path: Path, size: int) -> ImageFont.FreeTypeFont:
    return ImageFont.truetype(str(path), size=size)


def rounded_mask(size: tuple[int, int], radius: int) -> Image.Image:
    mask = Image.new("L", size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, size[0], size[1]), radius=radius, fill=255)
    return mask


def paste_center(base: Image.Image, overlay: Image.Image, center: tuple[int, int], mask: Image.Image | None = None) -> None:
    x = int(center[0] - overlay.width / 2)
    y = int(center[1] - overlay.height / 2)
    base.paste(overlay, (x, y), mask or overlay)


def fit_cover(image: Image.Image, target_size: tuple[int, int]) -> Image.Image:
    scale = max(target_size[0] / image.width, target_size[1] / image.height)
    resized = image.resize((int(image.width * scale), int(image.height * scale)), Image.Resampling.LANCZOS)
    left = (resized.width - target_size[0]) // 2
    top = (resized.height - target_size[1]) // 2
    return resized.crop((left, top, left + target_size[0], top + target_size[1]))


def fit_contain(image: Image.Image, max_size: tuple[int, int]) -> Image.Image:
    scale = min(max_size[0] / image.width, max_size[1] / image.height)
    resized = image.resize((max(1, int(image.width * scale)), max(1, int(image.height * scale))), Image.Resampling.LANCZOS)
    return resized


def alpha(color: tuple[int, int, int, int], opacity: float) -> tuple[int, int, int, int]:
    return color[:3] + (max(0, min(255, int(color[3] * opacity))),)


def draw_glow(canvas: Image.Image, center: tuple[int, int], radius: int, color: tuple[int, int, int, int], opacity: float) -> None:
    glow = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(glow)
    glow_color = color[:3] + (int(255 * opacity),)
    bounds = (center[0] - radius, center[1] - radius, center[0] + radius, center[1] + radius)
    draw.ellipse(bounds, fill=glow_color)
    glow = glow.filter(ImageFilter.GaussianBlur(radius=radius // 2))
    canvas.alpha_composite(glow)


def wrap_text(draw: ImageDraw.ImageDraw, text: str, text_font: ImageFont.ImageFont, max_width: int) -> list[str]:
    lines: list[str] = []
    current = ""
    for word in text.split():
        candidate = word if not current else f"{current} {word}"
        if draw.textbbox((0, 0), candidate, font=text_font)[2] <= max_width:
            current = candidate
        else:
            if current:
                lines.append(current)
            current = word
    if current:
        lines.append(current)
    return lines


def draw_pixel_chip(draw: ImageDraw.ImageDraw, bounds: tuple[int, int, int, int], text: str, fill: tuple[int, int, int, int], border: tuple[int, int, int, int], text_color: tuple[int, int, int, int], text_font: ImageFont.ImageFont) -> None:
    x0, y0, x1, y1 = bounds
    draw.rectangle((x0, y0, x1, y1), fill=fill, outline=border, width=3)
    draw.rectangle((x0 + 8, y0 + 8, x1 - 8, y0 + 16), fill=alpha(border, 0.45))
    bbox = draw.textbbox((0, 0), text, font=text_font)
    text_x = x0 + (x1 - x0 - (bbox[2] - bbox[0])) / 2
    text_y = y0 + (y1 - y0 - (bbox[3] - bbox[1])) / 2 - 4
    draw.text((text_x, text_y), text, font=text_font, fill=text_color)


def draw_card_shadow(canvas: Image.Image, bounds: tuple[int, int, int, int], radius: int, opacity: int = 120) -> None:
    x0, y0, x1, y1 = bounds
    shadow = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(shadow)
    draw.rounded_rectangle((x0 + 16, y0 + 20, x1 + 16, y1 + 20), radius=radius, fill=(0, 0, 0, opacity))
    shadow = shadow.filter(ImageFilter.GaussianBlur(18))
    canvas.alpha_composite(shadow)


def draw_screenshot_card(canvas: Image.Image, spec: CardSpec, ring_color: tuple[int, int, int, int]) -> None:
    x0, y0, x1, y1 = spec.bounds
    card_w = x1 - x0
    card_h = y1 - y0

    source = Image.open(ROOT / spec.path).convert("RGBA")
    original_w, original_h = source.size
    display = fit_contain(source, (card_w - 38, card_h - 38))
    scale = min((card_w - 38) / original_w, (card_h - 38) / original_h)

    overlay = Image.new("RGBA", display.size, (0, 0, 0, 0))
    overlay_draw = ImageDraw.Draw(overlay)
    for highlight in spec.highlights:
        left = int(highlight.left * scale)
        top = int(highlight.top * scale)
        right = int((highlight.left + highlight.width) * scale)
        bottom = int((highlight.top + highlight.height) * scale)
        overlay_draw.rounded_rectangle(
            (left, top, right, bottom),
            radius=18,
            outline=highlight.color,
            width=max(3, int(highlight.width_px * scale)),
        )
        overlay_draw.rounded_rectangle(
            (left - 10, top - 10, right + 10, bottom + 10),
            radius=26,
            outline=alpha(highlight.color, 0.35),
            width=max(2, int((highlight.width_px - 1) * scale)),
        )

    display = Image.alpha_composite(display, overlay)

    if spec.dim > 0:
        display = Image.blend(display, Image.new("RGBA", display.size, (0, 0, 0, 255)), spec.dim)

    frame = Image.new("RGBA", (card_w, card_h), (0, 0, 0, 0))
    frame_draw = ImageDraw.Draw(frame)
    frame_draw.rounded_rectangle((0, 0, card_w - 1, card_h - 1), radius=34, fill=(255, 255, 255, 18), outline=alpha(ring_color, 0.95), width=4)
    frame_draw.rounded_rectangle((12, 12, card_w - 13, card_h - 13), radius=28, outline=(237, 241, 238, 220), width=2)

    ribbon_y = 14
    ribbon_x = 30
    ribbon_h = 14
    palette = [AQUA, PEACH, LEMON, SKY, LIME, PINK]
    for idx, color in enumerate(palette):
        frame_draw.rectangle((ribbon_x + idx * 38, ribbon_y, ribbon_x + idx * 38 + 26, ribbon_y + ribbon_h), fill=alpha(color, 0.9))

    offset_x = (card_w - display.width) // 2
    offset_y = (card_h - display.height) // 2 + 6
    frame.alpha_composite(display, (offset_x, offset_y))

    if spec.rotate:
        rotated = frame.rotate(spec.rotate, resample=Image.Resampling.BICUBIC, expand=True)
        draw_card_shadow(canvas, (x0 - 20, y0 - 20, x1 + 20, y1 + 20), radius=34)
        paste_center(canvas, rotated, ((x0 + x1) // 2, (y0 + y1) // 2), rotated)
        card_bounds = (
            (x0 + x1) // 2 - rotated.width // 2,
            (y0 + y1) // 2 - rotated.height // 2,
            (x0 + x1) // 2 + rotated.width // 2,
            (y0 + y1) // 2 + rotated.height // 2,
        )
    else:
        draw_card_shadow(canvas, spec.bounds, radius=34)
        canvas.alpha_composite(frame, (x0, y0))
        card_bounds = spec.bounds

    draw = ImageDraw.Draw(canvas)
    chip_w = 216
    chip_h = 58
    chip_x = card_bounds[0] + 30
    chip_y = card_bounds[1] - 18
    draw_pixel_chip(
        draw,
        (chip_x, chip_y, chip_x + chip_w, chip_y + chip_h),
        spec.label,
        fill=(54, 72, 98, 215),
        border=spec.label_color,
        text_color=(255, 249, 235, 255),
        text_font=font(PIXEL_FONT, 24),
    )


def draw_caption_bubble(canvas: Image.Image, spec: PromoSpec) -> None:
    x0, y0, x1, y1 = spec.bubble_bounds
    bubble = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    bubble_draw = ImageDraw.Draw(bubble)
    bubble_draw.rounded_rectangle((x0, y0, x1, y1), radius=42, fill=PAPER, outline=spec.accent, width=8)

    badge_w = 248
    badge_h = 62
    badge_x = x0 + 32
    badge_y = y0 - 26
    bubble_draw.rounded_rectangle((badge_x, badge_y, badge_x + badge_w, badge_y + badge_h), radius=24, fill=spec.accent)
    badge_font = font(HAND_FONT_BOLD, 28)
    bubble_draw.text((badge_x + 22, badge_y + 10), "FEATURE SPOT", font=badge_font, fill=(255, 255, 255, 255))

    title_font = font(HAND_FONT_BOLD, 36)
    body_font = font(HAND_FONT, 26)

    bubble_draw.text((x0 + 40, y0 + 48), spec.title, font=title_font, fill=INK)

    body_width = (x1 - x0) - 84
    lines = wrap_text(bubble_draw, spec.body, body_font, body_width)
    text_y = y0 + 122
    for line in lines:
        bubble_draw.text((x0 + 42, text_y), line, font=body_font, fill=(61, 90, 129, 255))
        text_y += 38

    star_color = LEMON
    star_center = (x1 - 58, y0 + 66)
    bubble_draw.ellipse((star_center[0] - 9, star_center[1] - 9, star_center[0] + 9, star_center[1] + 9), fill=star_color)
    for dx, dy in ((0, -18), (18, 0), (0, 18), (-18, 0)):
        bubble_draw.line((star_center[0], star_center[1], star_center[0] + dx, star_center[1] + dy), fill=star_color, width=4)

    bubble = bubble.filter(ImageFilter.GaussianBlur(radius=0.3))
    canvas.alpha_composite(bubble)


def build_backdrop(spec: PromoSpec) -> Image.Image:
    base = Image.open(ROOT / spec.primary.path).convert("RGBA")
    bg = fit_cover(base, CANVAS_SIZE).filter(ImageFilter.GaussianBlur(radius=26))
    tint = Image.new("RGBA", CANVAS_SIZE, spec.backdrop)
    bg = Image.blend(bg, tint, 0.72)

    foreground = Image.new("RGBA", CANVAS_SIZE, (0, 0, 0, 0))
    fg_draw = ImageDraw.Draw(foreground)
    fg_draw.rectangle((0, 0, CANVAS_SIZE[0], 132), fill=alpha((255, 255, 255, 255), 0.06))
    fg_draw.rectangle((0, 132, CANVAS_SIZE[0], 220), fill=alpha((8, 14, 22, 255), 0.12))
    fg_draw.rectangle((0, 0, CANVAS_SIZE[0], CANVAS_SIZE[1]), outline=alpha((255, 255, 255, 255), 0.08), width=2)
    bg.alpha_composite(foreground)

    draw_glow(bg, (300, 170), 180, AQUA, 0.24)
    draw_glow(bg, (1580, 170), 170, LEMON, 0.22)
    draw_glow(bg, (250, 860), 150, LIME, 0.18)
    draw_glow(bg, (1560, 810), 170, PINK, 0.18)

    palette_strip = Image.new("RGBA", CANVAS_SIZE, (0, 0, 0, 0))
    strip_draw = ImageDraw.Draw(palette_strip)
    colors = [AQUA, PEACH, LEMON, SKY, LIME, PINK]
    width = CANVAS_SIZE[0] // len(colors)
    for idx, color in enumerate(colors):
        strip_draw.rectangle((idx * width, 0, (idx + 1) * width, 22), fill=alpha(color, 0.45))
    strip_draw.rectangle((0, 742, CANVAS_SIZE[0], 754), fill=alpha(AQUA, 0.35))
    bg.alpha_composite(palette_strip)

    return bg


def draw_header(canvas: Image.Image, spec: PromoSpec) -> None:
    draw = ImageDraw.Draw(canvas)
    chip_font = font(PIXEL_FONT, 28)
    draw_pixel_chip(draw, (62, 38, 360, 104), spec.eyebrow, fill=(68, 81, 109, 215), border=LEMON, text_color=(244, 247, 255, 255), text_font=chip_font)

    logo = Image.open(LOGO_PATH).convert("RGBA")
    logo = fit_contain(logo, (620, 280))
    paste_center(canvas, logo, (960, 122))

    line_y = 176
    draw.rectangle((646, line_y, 1274, line_y + 6), fill=alpha(AQUA, 0.65))
    subtitle_font = font(PIXEL_FONT_REGULAR, 24)
    subtitle = "REAL MONEY PRACTICE   LIGHT + DARK MODES"
    bbox = draw.textbbox((0, 0), subtitle, font=subtitle_font)
    draw.text(((CANVAS_SIZE[0] - (bbox[2] - bbox[0])) / 2, 184), subtitle, font=subtitle_font, fill=(230, 235, 244, 225))


def build_promo(spec: PromoSpec) -> Image.Image:
    canvas = build_backdrop(spec)
    draw_header(canvas, spec)
    draw_screenshot_card(canvas, spec.primary, spec.accent)
    draw_screenshot_card(canvas, spec.secondary, SKY if spec.accent == AQUA else AQUA)
    draw_caption_bubble(canvas, spec)
    return canvas


def promo_specs() -> Iterable[PromoSpec]:
    return [
        PromoSpec(
            filename="promo-01-light-and-dark.png",
            eyebrow="LIGHT + DARK",
            title="Light or Dark, Always Clear",
            body="Switch themes any time and keep the clean pixel look easy to read across desktop and mobile play.",
            accent=AQUA,
            backdrop=DARK_BG,
            primary=CardSpec(
                path="docs/screenshots/desktop-landscape/01-main-menu.png",
                bounds=(86, 254, 1138, 846),
                label="LIGHT MODE",
                label_color=AQUA,
                highlights=(
                    HighlightRect(1288, 26, 52, 52, LEMON, 5),
                    HighlightRect(453, 161, 455, 284, SKY, 5),
                ),
            ),
            secondary=CardSpec(
                path="docs/screenshots/mobile-portrait-dark/02-settings.png",
                bounds=(1160, 186, 1712, 906),
                label="DARK MODE",
                label_color=LEMON,
                highlights=(
                    HighlightRect(129, 353, 460, 58, AQUA, 6),
                    HighlightRect(413, 360, 166, 50, LIME, 5),
                ),
                rotate=-6,
            ),
            bubble_bounds=(1034, 706, 1850, 1002),
        ),
        PromoSpec(
            filename="promo-02-count-coins.png",
            eyebrow="COIN PRACTICE",
            title="Count Coins Step by Step",
            body="Bright labels and simple answer cards help kids add penny, nickel, dime, and quarter totals with confidence.",
            accent=LEMON,
            backdrop=(24, 34, 31, 255),
            primary=CardSpec(
                path="docs/screenshots/desktop-landscape/03-gameplay-coins.png",
                bounds=(78, 246, 1178, 860),
                label="LIGHT MODE",
                label_color=AQUA,
                highlights=(
                    HighlightRect(486, 272, 365, 92, AQUA, 5),
                    HighlightRect(405, 412, 174, 142, LIME, 5),
                ),
            ),
            secondary=CardSpec(
                path="docs/screenshots/desktop-landscape-dark/03-gameplay-coins.png",
                bounds=(1152, 262, 1800, 706),
                label="DARK MODE",
                label_color=LEMON,
                highlights=(
                    HighlightRect(405, 412, 174, 142, LIME, 5),
                ),
                rotate=4,
            ),
            bubble_bounds=(1036, 728, 1848, 1012),
        ),
        PromoSpec(
            filename="promo-03-make-change.png",
            eyebrow="MAKE CHANGE",
            title="Practice Real Change",
            body="Read the bill, spot the price, and choose the right change using real U.S. coins and bills.",
            accent=LIME,
            backdrop=(17, 28, 25, 255),
            primary=CardSpec(
                path="docs/screenshots/mobile-portrait-dark/05-gameplay-change.png",
                bounds=(116, 178, 792, 942),
                label="DARK MODE",
                label_color=LEMON,
                highlights=(
                    HighlightRect(21, 124, 685, 84, PEACH, 6),
                    HighlightRect(257, 556, 206, 151, LIME, 5),
                ),
            ),
            secondary=CardSpec(
                path="docs/screenshots/desktop-landscape/05-gameplay-change.png",
                bounds=(824, 266, 1808, 822),
                label="LIGHT MODE",
                label_color=AQUA,
                highlights=(
                    HighlightRect(29, 169, 673, 56, PEACH, 5),
                    HighlightRect(408, 413, 174, 142, LIME, 5),
                ),
                rotate=-3,
            ),
            bubble_bounds=(810, 744, 1838, 1012),
        ),
        PromoSpec(
            filename="promo-04-hints-and-settings.png",
            eyebrow="HELPFUL TOOLS",
            title="Friendly Hints and Big Controls",
            body="Auto hints, readable text, motion options, and large settings keep practice calm for every player.",
            accent=PINK,
            backdrop=(10, 18, 17, 255),
            primary=CardSpec(
                path="docs/screenshots/desktop-landscape-dark/06-hint-dialog.png",
                bounds=(92, 242, 1168, 846),
                label="HINT READY",
                label_color=PINK,
                highlights=(
                    HighlightRect(393, 292, 579, 184, LEMON, 5),
                    HighlightRect(594, 418, 142, 40, AQUA, 4),
                ),
            ),
            secondary=CardSpec(
                path="docs/screenshots/mobile-portrait/02-settings.png",
                bounds=(1182, 168, 1714, 930),
                label="BIG SETTINGS",
                label_color=AQUA,
                highlights=(
                    HighlightRect(128, 354, 460, 58, AQUA, 6),
                    HighlightRect(128, 557, 460, 58, LIME, 6),
                    HighlightRect(128, 489, 460, 58, PINK, 6),
                ),
                rotate=5,
            ),
            bubble_bounds=(1036, 730, 1848, 1008),
        ),
    ]


def main() -> None:
    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    for spec in promo_specs():
        image = build_promo(spec)
        image.save(OUTPUT_DIR / spec.filename)
        print(f"Saved {OUTPUT_DIR / spec.filename}")


if __name__ == "__main__":
    main()
