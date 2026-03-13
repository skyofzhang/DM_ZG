"""
抖音提审素材批量生成脚本
使用 Gemini Imagen 3 生成所有必要图片，并用 Pillow 精确裁剪到目标尺寸
"""

import os
import io
import time
from pathlib import Path
from google import genai
from google.genai import types
from PIL import Image, ImageDraw, ImageFont

API_KEY = "AIzaSyDK9GDom7djjKeXoTACnF5joVGseEZBM9U"
client = genai.Client(api_key=API_KEY)

OUTPUT_DIR = Path("Assets/SubmitAssets")
OUTPUT_DIR.mkdir(parents=True, exist_ok=True)


def gen_image(prompt: str, aspect: str, filename: str, target_size: tuple[int, int]):
    """生成图片并精确 resize 到目标尺寸"""
    print(f"\n▶ 生成 {filename} ({target_size[0]}x{target_size[1]})...")
    try:
        response = client.models.generate_images(
            model="imagen-3.0-generate-002",
            prompt=prompt,
            config=types.GenerateImagesConfig(
                number_of_images=1,
                aspect_ratio=aspect,
                safety_filter_level="BLOCK_ONLY_HIGH",
            ),
        )
        img_bytes = response.generated_images[0].image.image_bytes
        img = Image.open(io.BytesIO(img_bytes)).convert("RGB")

        # 先按比例缩放，再居中裁剪到精确尺寸
        tw, th = target_size
        src_w, src_h = img.size
        scale = max(tw / src_w, th / src_h)
        new_w = int(src_w * scale)
        new_h = int(src_h * scale)
        img = img.resize((new_w, new_h), Image.LANCZOS)
        left = (new_w - tw) // 2
        top = (new_h - th) // 2
        img = img.crop((left, top, left + tw, top + th))

        out_path = OUTPUT_DIR / filename
        img.save(out_path, "PNG", optimize=True)
        size_kb = out_path.stat().st_size // 1024
        print(f"  ✅ 已保存 {out_path}  ({size_kb} KB)")
        return True
    except Exception as e:
        print(f"  ❌ 失败: {e}")
        return False


def make_joystick_bg(filename: str, target_size: tuple[int, int]):
    """
    小摇杆背景图 750×104 —— 纯设计，不走 AI 生成（极宽细条不适合 AI）
    用 Pillow 生成一个渐变跑道风格横幅
    """
    print(f"\n▶ 绘制 {filename} ({target_size[0]}x{target_size[1]})...")
    tw, th = target_size
    img = Image.new("RGB", (tw, th))
    draw = ImageDraw.Draw(img)

    # 渐变背景：橙→黄
    for x in range(tw):
        r = int(255 - (x / tw) * 30)
        g = int(140 + (x / tw) * 60)
        b = 50
        draw.line([(x, 0), (x, th)], fill=(r, g, b))

    # 跑道线条
    for i in range(0, tw, 80):
        draw.rectangle([i, th // 2 - 3, i + 40, th // 2 + 3], fill=(255, 255, 255, 128))

    # 卡皮巴拉爪印装饰
    for i in range(30, tw, 120):
        cx, cy = i, th // 2
        draw.ellipse([cx - 8, cy - 10, cx + 8, cy + 10], fill=(210, 120, 30))
        for dx, dy in [(-6, -14), (6, -14), (-10, -8), (10, -8)]:
            draw.ellipse([cx + dx - 4, cy + dy - 4, cx + dx + 4, cy + dy + 4],
                         fill=(220, 140, 50))

    out_path = OUTPUT_DIR / filename
    img.save(out_path, "PNG")
    size_kb = out_path.stat().st_size // 1024
    print(f"  ✅ 已保存 {out_path}  ({size_kb} KB)")


def make_rules_sticker(filename: str):
    """
    规则贴纸 —— 用 Pillow 生成游戏规则卡片（含规则贴纸样式）
    尺寸参考：约 750×1334（手机截图风格）
    """
    print(f"\n▶ 绘制规则贴纸 {filename}...")
    W, H = 750, 1334
    img = Image.new("RGB", (W, H), (30, 20, 50))
    draw = ImageDraw.Draw(img)

    # 背景渐变（简单上下色块模拟）
    for y in range(H):
        t = y / H
        r = int(30 + t * 20)
        g = int(20 + t * 30)
        b = int(50 + t * 40)
        draw.line([(0, y), (W, y)], fill=(r, g, b))

    # 跑道背景
    draw.rectangle([0, 500, W, 900], fill=(60, 180, 60))
    for i in range(3):
        x = 150 + i * 225
        draw.rectangle([x - 8, 500, x + 8, 900], fill=(255, 255, 200))

    # 顶部标题
    try:
        font_large = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 56)
        font_mid   = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 36)
        font_small = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc",   28)
    except Exception:
        font_large = ImageFont.load_default()
        font_mid   = font_large
        font_small = font_large

    # 标题
    draw.text((W // 2, 60), "整蛊冲冲冲", font=font_large,
              fill=(255, 220, 50), anchor="mm", stroke_width=3, stroke_fill=(100, 50, 0))
    draw.text((W // 2, 130), "卡皮巴拉跑酷直播互动", font=font_mid,
              fill=(255, 255, 255), anchor="mm")

    # 规则贴纸区域
    draw.rounded_rectangle([40, 960, W - 40, 1280], radius=24,
                            fill=(20, 15, 40, 220), outline=(255, 200, 50), width=3)
    draw.text((W // 2, 990), "玩法规则", font=font_mid,
              fill=(255, 200, 50), anchor="mm")

    rules = [
        "◆ W/↑ 加速  S/↓ 减速  A/← 左移  D/→ 右移",
        "◆ 空格键跳跃，可躲避障碍物",
        "◆ 观众送礼物可派遣障碍动物整蛊主播",
        "◆ 被障碍碰撞将减速，成功躲避无惩罚",
        "◆ 尽可能跑出最远距离，挑战终点！",
        "◆ 弹幕发"冲"或"666"可免费派遣小猪",
    ]
    for i, rule in enumerate(rules):
        draw.text((70, 1040 + i * 38), rule, font=font_small, fill=(220, 220, 220))

    out_path = OUTPUT_DIR / filename
    img.save(out_path, "PNG")
    size_kb = out_path.stat().st_size // 1024
    print(f"  ✅ 已保存 {out_path}  ({size_kb} KB)")


# ─── 主流程 ────────────────────────────────────────────────────────────────────

tasks = [
    {
        "filename": "icon_132x132.png",
        "size": (132, 132),
        "aspect": "1:1",
        "prompt": (
            "Cute cartoon capybara face as a mobile game app icon. "
            "Round chubby face, big shiny eyes, golden-brown fur, red headband, "
            "happy smile showing small teeth. Bright warm orange-to-yellow gradient background. "
            "Flat cartoon illustration style, vibrant colors, bold outlines. "
            "Square composition, character centered, no text, no letters."
        ),
    },
    {
        "filename": "intro_horizontal_548x260.png",
        "size": (548, 260),
        "aspect": "16:9",
        "prompt": (
            "Wide game banner for a Chinese Douyin live streaming game called 整蛊冲冲冲. "
            "A cute cartoon capybara hero running fast on a colorful 3D endless track. "
            "Various obstacle animals (small pigs, bears, elephants) approaching from behind. "
            "Audience gift icons (hearts, gold coins) floating in the air. "
            "Bright cartoon art style, orange and green color scheme, energetic and fun. "
            "Chinese characters 整蛊冲冲冲 in bold yellow on the left. Wide landscape composition."
        ),
    },
    {
        "filename": "intro_vertical_1_501x600.png",
        "size": (501, 600),
        "aspect": "3:4",
        "prompt": (
            "Portrait mobile game screenshot. Cute cartoon capybara running on a wide 3D colorful track. "
            "Multiple obstacle animals (pig, bear, cow herd) visible ahead on the track. "
            "Top HUD bar shows distance '358m' and countdown timer '12:34'. "
            "Speed indicator on the side. Bright cartoon style, vibrant orange and green colors. "
            "Portrait aspect ratio, game UI elements visible."
        ),
    },
    {
        "filename": "intro_vertical_2_501x600.png",
        "size": (501, 600),
        "aspect": "3:4",
        "prompt": (
            "Portrait mobile game screenshot. Cute cartoon capybara jumping over a large elephant obstacle. "
            "Mid-air jump pose with sparkle and star effects around the character. "
            "Background shows live stream audience donations: pink hearts, gold coins, gift box icons raining down. "
            "Gift notification popup 观众送出爱的爆炸. Festive colorful atmosphere. "
            "Bottom shows WASD keyboard control icons. Cartoon style, vibrant colors."
        ),
    },
    {
        "filename": "mobile_guide_1029x579.png",
        "size": (1029, 579),
        "aspect": "16:9",
        "prompt": (
            "Wide instructional guide image for a Chinese mobile live streaming game 整蛊冲冲冲. "
            "Shows how to play: left side shows keyboard controls (W up, S down, A left, D right, Space jump) "
            "with arrow icons. Right side shows how audience sends gifts to spawn obstacle animals. "
            "Center shows cute capybara running on a track. "
            "Clean modern infographic design, Chinese labels, bright colors, white background sections, "
            "clear icons and arrows, professional game guide style."
        ),
    },
]

for task in tasks:
    gen_image(task["prompt"], task["aspect"], task["filename"], task["size"])
    time.sleep(2)  # 避免触发速率限制

# 非 AI 生成的两张
make_joystick_bg("joystick_bg_750x104.png", (750, 104))
make_rules_sticker("rules_sticker.png")

print("\n\n🎉 全部完成！文件保存在 Assets/SubmitAssets/")
print("\n文件列表：")
for f in sorted(OUTPUT_DIR.glob("*.png")):
    kb = f.stat().st_size // 1024
    print(f"  {f.name}  ({kb} KB)")
