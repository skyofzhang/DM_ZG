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
    print(f"Gen {filename} {target_size}...")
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
        print(f"  OK {out_path}  {out_path.stat().st_size//1024} KB")
        return True
    except Exception as e:
        print(f"  FAIL: {e}")
        return False
