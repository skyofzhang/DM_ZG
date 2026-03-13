# -*- coding: utf-8 -*-
import os, io, time
from pathlib import Path
from google import genai
from google.genai import types
from PIL import Image, ImageDraw, ImageFont

API_KEY = "AIzaSyDK9GDom7djjKeXoTACnF5joVGseEZBM9U"
client = genai.Client(api_key=API_KEY)
OUTPUT_DIR = Path("Assets/SubmitAssets")
OUTPUT_DIR.mkdir(parents=True, exist_ok=True)

def gen_image(prompt, aspect, filename, target_size):
    print(f"
▶ 生成 {filename} ({target_size[0]}x{target_size[1]})...")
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
        tw, th = target_size
        src_w, src_h = img.size
        scale = max(tw / src_w, th / src_h)
        new_w, new_h = int(src_w * scale), int(src_h * scale)
        img = img.resize((new_w, new_h), Image.LANCZOS)
        left = (new_w - tw) // 2
        top  = (new_h - th) // 2
        img = img.crop((left, top, left + tw, top + th))
        out_path = OUTPUT_DIR / filename
        img.save(out_path, "PNG")
        print(f"  ✅ 已保存 {out_path}  ({out_path.stat().st_size//1024} KB)")
        return True
    except Exception as e:
        print(f"  ❌ 失败: {e}")
        return False

def make_joystick_bg():
    print("
▶ 绘制小摇杆背景图 750x104...")
    W, H = 750, 104
    img = Image.new("RGB", (W, H))
    draw = ImageDraw.Draw(img)
    for x in range(W):
        r = int(255 - (x/W)*30)
        g = int(140 + (x/W)*60)
        b = 50
        draw.line([(x,0),(x,H)], fill=(r,g,b))
    for i in range(0, W, 80):
        draw.rectangle([i, H//2-3, i+40, H//2+3], fill=(255,255,220))
    for i in range(30, W, 120):
        cx, cy = i, H//2
        draw.ellipse([cx-8, cy-10, cx+8, cy+10], fill=(210,120,30))
        for dx,dy in [(-6,-14),(6,-14),(-10,-8),(10,-8)]:
            draw.ellipse([cx+dx-4, cy+dy-4, cx+dx+4, cy+dy+4], fill=(220,140,50))
    out_path = OUTPUT_DIR / "joystick_bg_750x104.png"
    img.save(out_path, "PNG")
    print(f"  ✅ 已保存 {out_path}  ({out_path.stat().st_size//1024} KB)")

def make_rules_sticker():
    print("
▶ 绘制规则贴纸...")
    title1 = "整蛊冲冲冲"
    title2 = "卡皮巴拉跑酷直播互动"
    rules_title = "玩法规则"
    rules = [
        "◆ W/↑ 加速  S/↓ 减速  A/← 左移  D/→ 右移",
        "◆ 空格键跳跃，可躲避障碍物",
        "◆ 观众送礼物可派遣障碍动物整蛊主播",
        "◆ 被障碍碰撞将减速，成功躲避无惩罚",
        "◆ 尽可能跑出最远距离，挑战终点！",
        "◆ 弹幕发 冲 或 666 可免费派遣小猪",
    ]
    W, H = 750, 1334
    img = Image.new("RGB", (W, H))
    draw = ImageDraw.Draw(img)
    for y in range(H):
        t = y/H
        r = int(30 + t*20); g = int(20 + t*30); b = int(50 + t*40)
        draw.line([(0,y),(W,y)], fill=(r,g,b))
    draw.rectangle([0,500,W,900], fill=(60,180,60))
    for i in range(3):
        x = 150 + i*225
        draw.rectangle([x-8,500,x+8,900], fill=(255,255,200))
    fonts_path = [
        "C:/Windows/Fonts/msyhbd.ttc",
        "C:/Windows/Fonts/simhei.ttf",
        "C:/Windows/Fonts/simsun.ttc",
    ]
    def load_font(size):
        for fp in fonts_path:
            try: return ImageFont.truetype(fp, size)
            except: pass
        return ImageFont.load_default()
    fl = load_font(56); fm = load_font(36); fs = load_font(28)
    draw.text((W//2, 60), title1, font=fl, fill=(255,220,50), anchor="mm",
              stroke_width=3, stroke_fill=(100,50,0))
    draw.text((W//2,130), title2, font=fm, fill=(255,255,255), anchor="mm")
    draw.rounded_rectangle([40,960,W-40,1300], radius=24,
                            fill=(20,15,40), outline=(255,200,50), width=3)
    draw.text((W//2,995), rules_title, font=fm, fill=(255,200,50), anchor="mm")
    for i, rule in enumerate(rules):
        draw.text((70, 1045+i*40), rule, font=fs, fill=(220,220,220))
    out_path = OUTPUT_DIR / "rules_sticker.png"
    img.save(out_path, "PNG")
    print(f"  ✅ 已保存 {out_path}  ({out_path.stat().st_size//1024} KB)")

tasks = [
    ("icon_132x132.png", (132,132), "1:1",
     "Cute cartoon capybara face as a mobile game app icon. Round chubby face, big shiny eyes, "
     "golden-brown fur, red headband, happy smile. Bright warm orange-to-yellow gradient background. "
     "Flat cartoon illustration style, vibrant colors, bold outlines. Square, no text."),
    ("intro_horizontal_548x260.png", (548,260), "16:9",
     "Wide game banner for a Chinese Douyin live streaming capybara running game. "
     "A cute cartoon capybara hero sprinting on a colorful 3D endless track, obstacle animals "
     "(pigs, bears, elephants) chasing behind. Gift icons (hearts, coins) floating in air. "
     "Bright cartoon style, orange and green colors. Bold text on left. Wide landscape."),
    ("intro_vertical_1_501x600.png", (501,600), "3:4",
     "Portrait mobile game screenshot. Cute cartoon capybara running on a wide 3D colorful track. "
     "Obstacle animals (pig, bear, cow herd) visible ahead. Top HUD bar shows distance 358m and "
     "timer 12:34. Speed indicator on side. Bright cartoon style, orange and green colors."),
    ("intro_vertical_2_501x600.png", (501,600), "3:4",
     "Portrait mobile game screenshot. Cute cartoon capybara jumping over a large elephant. "
     "Mid-air jump with sparkle effects. Audience donation icons (hearts, coins, gift boxes) raining down. "
     "Gift popup notification visible. Bottom shows WASD keyboard icons. Festive colorful cartoon style."),
    ("mobile_guide_1029x579.png", (1029,579), "16:9",
     "Wide instructional guide for a Chinese mobile live streaming game. "
     "Left side: keyboard control diagram with W/A/S/D arrows and Space bar for jump. "
     "Center: cute capybara running on a track. Right: audience gift icons with obstacle animals. "
     "Clean infographic design, Chinese and English labels, bright colors, professional game guide."),
]

for fname, size, aspect, prompt in tasks:
    gen_image(prompt, aspect, fname, size)
    time.sleep(3)

make_joystick_bg()
make_rules_sticker()

print("

🎉 全部完成！文件保存在 Assets/SubmitAssets/")
for f in sorted(OUTPUT_DIR.glob("*.png")):
    print(f"  {f.name}  ({f.stat().st_size//1024} KB)")
