#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Guliston RP — xarita konfiguratsiyasi generatori.

Bu skript bitta manbadan quyidagi fayllarni yaratadi:
  - Assets/Resources/World/guliston_world.json  (Unity JsonUtility o'qiydigan runtime konfiguratsiya)
  - Docs/CHUNK_MAP.md                           (36 chunk jadvali va xarita tavsifi)

Ishlatish (loyiha ildizidan):
    python3 Tools/generate_world_layout.py

Qoidalar:
  - Dunyo 3000 x 3000 m, markazi (0, 0), burchagi (-1500, -1500).
  - Chunk 500 x 500 m, 6 x 6 = 36 ta.
  - gx: 0 (g'arb) -> 5 (sharq), gz: 0 (janub) -> 5 (shimol).
      - Har bir "place" koordinatasi o'z chunkining markazidan (dx, dz) siljish sifatida beriladi.
    |dx|, |dz| <= 200 (chunk yarim tomoni 250 m), shuning uchun joy doim o'z chunkida qoladi.
    - Chunkni prefab o'rniga additive sahna orqali yuklash uchun uning (gx, gz) kalitini
      SCENE_CHUNKS lug'atiga qo'shing (pastda). Shunda JSON'da prefabPath bo'shashadi va
      sceneName to'ldiriladi; sahna Build Settings ro'yxatida bo'lishi kerak.
"""

from __future__ import annotations

import json
from collections import Counter, OrderedDict
from pathlib import Path

WORLD_NAME = "Guliston"
WORLD_SIZE = 3000
CHUNK_SIZE = 500
GRID = WORLD_SIZE // CHUNK_SIZE
ORIGIN = -WORLD_SIZE // 2
MIN_HALF_EXTENT = 250 - 40  # Chunk chetidan kamida 40 m ichkarida qolish uchun.

# Ixtiyoriy: additive sahna orqali yuklanadigan chunklar.
# Misol: SCENE_CHUNKS = {(3, 3): "chunk_3_3"}  -> shu chunk uchun sceneName = "chunk_3_3", prefabPath = "".
SCENE_CHUNKS: dict[tuple[int, int], str] = {}

ROOT = Path(__file__).resolve().parent.parent
JSON_PATH = ROOT / "Assets" / "Resources" / "World" / "guliston_world.json"
MAP_DOC_PATH = ROOT / "Docs" / "CHUNK_MAP.md"

# Har bir chunk: (gx, gz): (hudud nomi, prefablar ro'yxati, joylar ro'yxati)
# Joy: (nomi, turi, dx, dz) — dx, dz chunk markazidan metrlarda.
CHUNKS = OrderedDict(
    [
        # ------------------------------------------------------------------ gz = 5 (shimol)
        (
            (0, 5),
            (
                "Shimoli-g'arbiy istirohat zonasi",
                [
                    "Residential/mahalla_4qavat_A",
                    "Parks/sport_maydonchasi",
                    "Commercial/minimarket_24_7_A",
                ],
                [
                    ("Shimoliy sport majmuasi", "sport", 0, 40),
                    ("Shimoli-g'arbiy mahalla", "mahalla", 150, -130),
                    ("Minimarket 24/7", "minimarket", -150, -160),
                ],
            ),
        ),
        (
            (1, 5),
            (
                "Gulistonland madaniyat va istirohat bog'i",
                [
                    "Parks/gulistonland_kirish_darvozasi",
                    "Parks/gulistonland_attraksionlar",
                    "Parks/gulistonland_food_kort",
                    "Residential/mahalla_5qavat_A",
                ],
                [
                    ("Gulistonland madaniyat va istirohat bog'i", "gulistonland", 0, 40),
                    ("Gulistonland kirish darvozasi", "park_kirish", -30, -190),
                    ("Gulistonland attraksionlar maydoni", "attraksion", 120, 100),
                    ("Gulistonland food-kort", "food_kort", -150, 140),
                ],
            ),
        ),
        (
            (2, 5),
            (
                "O'zbekiston–Xitoy do'stlik bog'i",
                [
                    "Parks/dostlik_bogi_pagoda",
                    "Parks/dostlik_bogi_ko_l",
                    "Parks/choyxona_bog",
                    "Residential/mahalla_4qavat_B",
                ],
                [
                    ("O'zbekiston–Xitoy do'stlik bog'i", "dostlik_bogi", 0, 30),
                    ("Do'stlik bog'i pagodasi", "pagoda", 120, 100),
                    ("Do'stlik bog'i ko'li", "ko_l", -20, 150),
                    ("Do'stlik bog'i choyxonasi", "choyxona", -140, 130),
                ],
            ),
        ),
        (
            (3, 5),
            (
                "Shimoli-sharqiy ta'lim va mahalla zonasi",
                [
                    "Residential/mahalla_5qavat_B",
                    "Residential/mahalla_4qavat_C",
                    "Education/maktab_24",
                    "Commercial/minimarket_24_7_B",
                ],
                [
                    ("24-umumta'lim maktabi", "maktab", 0, 60),
                    ("Shimoli-sharqiy mahalla", "mahalla", 150, -130),
                    ("Minimarket 24/7", "minimarket", -150, -140),
                ],
            ),
        ),
        (
            (4, 5),
            (
                "Shimoli-sharqiy turar-joy dahasi",
                [
                    "Residential/mahalla_4qavat_A",
                    "Residential/mahalla_5qavat_A",
                    "Commercial/minimarket_24_7_C",
                    "Service/zapravka_A",
                ],
                [
                    ("Shimoli-sharqiy mahalla", "mahalla", 10, -60),
                    ("Zapravka №1 (Shimoli-sharq)", "zapravka", -140, -160),
                    ("Minimarket 24/7", "minimarket", 140, 110),
                ],
            ),
        ),
        (
            (5, 5),
            (
                "Sharqiy darvoza mahallasi",
                [
                    "Residential/mahalla_4qavat_B",
                    "Residential/mahalla_5qavat_C",
                    "Food/choyxona_A",
                    "Commercial/minimarket_24_7_A",
                ],
                [
                    ("Sharqiy darvoza mahallasi", "mahalla", 0, -100),
                    ("Sharqiy choyxona", "choyxona", -140, 120),
                    ("Minimarket 24/7", "minimarket", 150, 130),
                ],
            ),
        ),
        # ------------------------------------------------------------------ gz = 4
        (
            (0, 4),
            (
                "Shimoli-g'arbiy mahalla va maktab",
                [
                    "Residential/mahalla_5qavat_A",
                    "Residential/mahalla_4qavat_B",
                    "Education/maktab_13",
                    "Service/zapravka_B",
                    "Commercial/minimarket_24_7_B",
                ],
                [
                    ("13-maktab", "maktab", 70, 80),
                    ("Zapravka №2 (Shimoli-g'arb)", "zapravka", 150, -150),
                    ("Minimarket 24/7", "minimarket", -150, -120),
                ],
            ),
        ),
        (
            (1, 4),
            (
                "Universitet kampusi",
                [
                    "Education/universitet_asosiy_bino",
                    "Residential/mahalla_4qavat_C",
                    "Food/choyxona_A",
                    "Commercial/minimarket_24_7_C",
                ],
                [
                    ("Guliston davlat universiteti", "universitet", -30, 40),
                    ("Talabalar choyxonasi", "choyxona", 150, 120),
                    ("Minimarket 24/7", "minimarket", 150, -150),
                ],
            ),
        ),
        (
            (2, 4),
            (
                "G'arbiy markaz mahallasi",
                [
                    "Residential/mahalla_5qavat_B",
                    "Residential/mahalla_4qavat_A",
                    "Commercial/minimarket_24_7_C",
                    "Food/choyxona_B",
                ],
                [
                    ("G'arbiy markaz choyxonasi", "choyxona", 30, 100),
                    ("G'arbiy markaz mahallasi", "mahalla", -140, -140),
                    ("Minimarket 24/7", "minimarket", 160, -120),
                ],
            ),
        ),
        (
            (3, 4),
            (
                "Shimoliy markaz va savdo kvartali",
                [
                    "Commercial/kiyim_dokoni",
                    "Commercial/biznes_markaz_A",
                    "Residential/mahalla_4qavat_C",
                    "Commercial/minimarket_24_7_A",
                ],
                [
                    ("Kiyim do'koni 'Guliston Style'", "kiyim_dokoni", -20, 20),
                    ("Shimoliy biznes markazi", "biznes_markaz", 150, 120),
                    ("Minimarket 24/7", "minimarket", -150, -160),
                ],
            ),
        ),
        (
            (4, 4),
            (
                "Shimoli-sharqiy servis zonasi",
                [
                    "Service/avtoservis_ustaxona",
                    "Service/zapravka_C",
                    "Residential/mahalla_5qavat_A",
                    "Commercial/minimarket_24_7_B",
                ],
                [
                    ("Avtoservis 'Guliston Motors'", "avtoservis", -20, -20),
                    ("Zapravka №3 (Sharqiy)", "zapravka", 150, -140),
                    ("Minimarket 24/7", "minimarket", -150, 150),
                ],
            ),
        ),
        (
            (5, 4),
            (
                "Sharqiy sanoat va servis zonasi",
                [
                    "Industrial/ombor_A",
                    "Service/avtoservis_ustaxona",
                    "Residential/mahalla_4qavat_B",
                    "Food/choyxona_B",
                ],
                [
                    ("Sharqiy avtoservis", "avtoservis", 0, 30),
                    ("Sharqiy ombor bazasi", "ombor", 140, 140),
                    ("Choyxona 'Sharq'", "choyxona", -140, -140),
                ],
            ),
        ),
        # ------------------------------------------------------------------ gz = 3
        (
            (0, 3),
            (
                "G'arbiy mahalla va bog'",
                [
                    "Residential/mahalla_4qavat_A",
                    "Residential/mahalla_5qavat_B",
                    "Parks/mahalla_bog_i",
                    "Commercial/minimarket_24_7_C",
                ],
                [
                    ("G'arbiy mahalla bog'i", "mahalla_bog_i", 20, 30),
                    ("G'arbiy mahalla", "mahalla", -140, -140),
                    ("Minimarket 24/7", "minimarket", 150, -150),
                ],
            ),
        ),
        (
            (1, 3),
            (
                "Tibbiyot va jamoat xizmatlari zonasi",
                [
                    "Healthcare/shifoxona_asosiy_bino",
                    "Healthcare/shifoxona_shoshilinch",
                    "Residential/mahalla_5qavat_A",
                    "Commercial/minimarket_24_7_A",
                ],
                [
                    ("Sirdaryo viloyat shifoxonasi", "shifoxona", 10, 40),
                    ("Shoshilinch tibbiy yordam bo'limi", "shifoxona", -110, -120),
                    ("Minimarket 24/7", "minimarket", 150, -140),
                ],
            ),
        ),
        (
            (2, 3),
            (
                "Hokimlik va ma'muriy markaz",
                [
                    "Civic/hokimlik_binosi",
                    "Civic/hokimlik_maydoni",
                    "Residential/mahalla_5qavat_C",
                    "Commercial/minimarket_24_7_B",
                ],
                [
                    ("Sirdaryo viloyati hokimligi", "hokimlik", 0, 30),
                    ("Hokimlik maydoni", "maydon", 110, -90),
                    ("Minimarket 24/7", "minimarket", -150, -130),
                ],
            ),
        ),
        (
            (3, 3),
            (
                "Markaziy maydon",
                [
                    "Civic/markaziy_maydon",
                    "Civic/markaziy_fontan",
                    "Civic/amir_temur_haykali",
                    "Food/kafe_markaziy",
                    "Residential/mahalla_5qavat_A",
                ],
                [
                    ("Markaziy maydon", "markaziy_maydon", 0, 0),
                    ("Markaziy fontan", "fontan", 60, 60),
                    ("Amir Temur haykali", "haykal", -40, 120),
                    ("Kafe 'Markaziy'", "kafe", 150, -150),
                ],
            ),
        ),
        (
            (4, 3),
            (
                "Sharqiy savdo kvartali",
                [
                    "Commercial/savdo_markazi_A",
                    "Residential/mahalla_5qavat_B",
                    "Commercial/minimarket_24_7_C",
                    "Food/choyxona_A",
                ],
                [
                    ("Sharqiy savdo markazi", "savdo_markazi", 0, 30),
                    ("Choyxona 'Guliston'", "choyxona", -140, -140),
                    ("Minimarket 24/7", "minimarket", 140, 150),
                ],
            ),
        ),
        (
            (5, 3),
            (
                "Sharqiy mahalla va maktab",
                [
                    "Residential/mahalla_4qavat_C",
                    "Residential/mahalla_5qavat_A",
                    "Education/maktab_7",
                    "Commercial/minimarket_24_7_B",
                ],
                [
                    ("7-maktab", "maktab", 20, 60),
                    ("Sharqiy mahalla", "mahalla", -130, -150),
                    ("Minimarket 24/7", "minimarket", 150, -140),
                ],
            ),
        ),
        # ------------------------------------------------------------------ gz = 2
        (
            (0, 2),
            (
                "Janubi-g'arbiy mahalla",
                [
                    "Residential/mahalla_4qavat_A",
                    "Residential/mahalla_5qavat_C",
                    "Food/choyxona_B",
                    "Commercial/minimarket_24_7_A",
                ],
                [
                    ("Janubi-g'arbiy choyxona", "choyxona", 20, 50),
                    ("Janubi-g'arbiy mahalla", "mahalla", -130, -130),
                    ("Minimarket 24/7", "minimarket", 150, -140),
                ],
            ),
        ),
        (
            (1, 2),
            (
                "Ichki ishlar va xavfsizlik zonasi",
                [
                    "Civic/iib_ypx_binosi",
                    "Civic/ypx_avtoturargohi",
                    "Residential/mahalla_5qavat_A",
                    "Commercial/minimarket_24_7_B",
                ],
                [
                    ("Ichki ishlar bo'limi (YPX)", "ypx", 0, 40),
                    ("YPX avtoturargohi", "ypx", 130, 20),
                    ("Minimarket 24/7", "minimarket", -140, -150),
                ],
            ),
        ),
        (
            (2, 2),
            (
                "Markaziy bozor",
                [
                    "Market/bozor_kirish_darvozasi",
                    "Market/bozor_osh_rastasi",
                    "Market/bozor_somsa_rastasi",
                    "Market/bozor_lagmon_rastasi",
                    "Market/bozor_sabzavot_qatori",
                    "Commercial/minimarket_24_7_C",
                ],
                [
                    ("Markaziy bozor", "bozor", 0, 0),
                    ("Osh rastalari", "osh_rastasi", -110, 80),
                    ("Somsa rastalari", "somsa_rastasi", -40, 130),
                    ("Lag'mon rastalari", "lagmon_rastasi", 100, 100),
                    ("Sabzavot qatori", "sabzavot_qatori", 130, -80),
                    ("Minimarket 24/7", "minimarket", -140, -150),
                ],
            ),
        ),
        (
            (3, 2),
            (
                "Madaniyat kvartali",
                [
                    "Culture/drama_teatri",
                    "Culture/olkashunoslik_muzeyi",
                    "Culture/markaziy_kutubxona",
                    "Residential/mahalla_4qavat_B",
                ],
                [
                    ("Guliston davlat drama teatri", "drama_teatri", -80, 70),
                    ("O'lkashunoslik muzeyi", "muzey", 100, 100),
                    ("Markaziy kutubxona", "kutubxona", 0, -110),
                    ("Madaniyat kvartali mahallasi", "mahalla", -150, -140),
                ],
            ),
        ),
        (
            (4, 2),
            (
                "Avtosalon va servis zonasi",
                [
                    "Commercial/avtosalon_asosiy_bino",
                    "Commercial/avtosalon_ko_rgazma",
                    "Residential/mahalla_4qavat_C",
                    "Commercial/minimarket_24_7_A",
                ],
                [
                    ("Avtosalon 'Guliston Auto'", "avtosalon", -20, 20),
                    ("Avtosalon ko'rgazma maydoni", "avtosalon", 130, 20),
                    ("Minimarket 24/7", "minimarket", -140, -150),
                ],
            ),
        ),
        (
            (5, 2),
            (
                "Janubi-sharqiy xizmat zonasi",
                [
                    "Service/avtoservis_ustaxona",
                    "Service/zapravka_C",
                    "Residential/mahalla_4qavat_A",
                    "Food/choyxona_A",
                ],
                [
                    ("Avtoservis 'Usta'", "avtoservis", 0, 40),
                    ("Zapravka №4 (Janubi-sharq)", "zapravka", -140, 130),
                    ("Choyxona 'Shod'", "choyxona", 140, -140),
                ],
            ),
        ),
        # ------------------------------------------------------------------ gz = 1
        (
            (0, 1),
            (
                "Janubi-g'arbiy ta'lim va mahalla zonasi",
                [
                    "Residential/mahalla_5qavat_A",
                    "Residential/mahalla_4qavat_B",
                    "Education/maktab_5",
                    "Commercial/minimarket_24_7_A",
                ],
                [
                    ("5-maktab", "maktab", 0, 60),
                    ("Janubi-g'arbiy mahalla", "mahalla", -140, -130),
                    ("Minimarket 24/7", "minimarket", 140, -140),
                ],
            ),
        ),
        (
            (1, 1),
            (
                "Janubi-g'arbiy xizmat ko'rsatish zonasi",
                [
                    "Service/zapravka_A",
                    "Service/avtoyuvish",
                    "Residential/mahalla_4qavat_C",
                    "Food/choyxona_B",
                ],
                [
                    ("Zapravka №5 (Janubi-g'arb)", "zapravka", 0, 40),
                    ("Avtoyuvish shoxobchasi", "avtoyuvish", 140, 100),
                    ("Choyxona 'Mahalla'", "choyxona", -130, -140),
                ],
            ),
        ),
        (
            (2, 1),
            (
                "Janubiy markaz mahallasi",
                [
                    "Residential/mahalla_5qavat_C",
                    "Residential/mahalla_4qavat_A",
                    "Food/choyxona_A",
                    "Commercial/minimarket_24_7_B",
                ],
                [
                    ("Choyxona 'Guliston'", "choyxona", 20, 50),
                    ("Janubiy markaz mahallasi", "mahalla", -130, -130),
                    ("Minimarket 24/7", "minimarket", 150, -140),
                ],
            ),
        ),
        (
            (3, 1),
            (
                "Avtovokzal va transport tuguni",
                [
                    "Transport/avtovokzal_binosi",
                    "Transport/avtovokzal_perronlari",
                    "Transport/avtovokzal_avtoturargohi",
                    "Commercial/minimarket_24_7_C",
                    "Residential/mahalla_4qavat_B",
                ],
                [
                    ("Guliston avtovokzali", "avtovokzal", 0, 40),
                    ("Avtovokzal perronlari", "avtovokzal", 130, 20),
                    ("Minimarket 24/7", "minimarket", -140, -150),
                ],
            ),
        ),
        (
            (4, 1),
            (
                "Janubi-sharqiy savdo va xizmat zonasi",
                [
                    "Service/zapravka_B",
                    "Commercial/savdo_markazi_B",
                    "Residential/mahalla_5qavat_A",
                    "Commercial/minimarket_24_7_A",
                ],
                [
                    ("Zapravka №6 (Janubi-sharq)", "zapravka", -130, 130),
                    ("Savdo markazi 'Janubiy'", "savdo_markazi", 20, 30),
                    ("Minimarket 24/7", "minimarket", 140, -140),
                ],
            ),
        ),
        (
            (5, 1),
            (
                "Janubi-sharqiy mahalla va maktab",
                [
                    "Residential/mahalla_4qavat_B",
                    "Residential/mahalla_5qavat_B",
                    "Education/maktab_18",
                    "Commercial/minimarket_24_7_C",
                ],
                [
                    ("18-maktab", "maktab", 0, 50),
                    ("Janubi-sharqiy mahalla", "mahalla", -140, -130),
                    ("Minimarket 24/7", "minimarket", 140, -140),
                ],
            ),
        ),
        # ------------------------------------------------------------------ gz = 0 (janub)
        (
            (0, 0),
            (
                "Janubiy kirish mahallasi",
                [
                    "Residential/mahalla_4qavat_A",
                    "Residential/mahalla_5qavat_C",
                    "Parks/mahalla_bog_i",
                    "Commercial/minimarket_24_7_B",
                ],
                [
                    ("Janubiy kirish mahallasi", "mahalla", 0, -20),
                    ("Mahalla bog'i", "mahalla_bog_i", 130, 100),
                    ("Minimarket 24/7", "minimarket", -140, 140),
                ],
            ),
        ),
        (
            (1, 0),
            (
                "Janubi-g'arbiy sanoat va servis zonasi",
                [
                    "Industrial/ombor_A",
                    "Service/avtoservis_ustaxona",
                    "Residential/mahalla_4qavat_C",
                    "Food/choyxona_B",
                ],
                [
                    ("Janubi-g'arbiy avtoservis", "avtoservis", 0, 20),
                    ("Janubi-g'arbiy ombor bazasi", "ombor", 140, 120),
                    ("Choyxona 'Janub'", "choyxona", -140, -140),
                ],
            ),
        ),
        (
            (2, 0),
            (
                "Janubiy bog' va istirohat zonasi",
                [
                    "Parks/janubiy_bog_kirish",
                    "Parks/janubiy_bog_sayilgoh",
                    "Residential/mahalla_4qavat_A",
                    "Commercial/minimarket_24_7_A",
                ],
                [
                    ("Janubiy bog'", "bog", 0, 20),
                    ("Janubiy bog' sayilgohi", "sayilgoh", 100, 100),
                    ("Minimarket 24/7", "minimarket", -140, -150),
                ],
            ),
        ),
        (
            (3, 0),
            (
                "Janubiy darvoza va xizmat zonasi",
                [
                    "Residential/mahalla_5qavat_A",
                    "Residential/mahalla_4qavat_B",
                    "Service/zapravka_B",
                    "Commercial/minimarket_24_7_C",
                ],
                [
                    ("Zapravka №7 (Janubiy darvoza)", "zapravka", 0, 100),
                    ("Janubiy darvoza mahallasi", "mahalla", -140, -100),
                    ("Minimarket 24/7", "minimarket", 140, -140),
                ],
            ),
        ),
        (
            (4, 0),
            (
                "Janubi-sharqiy ishlab chiqarish zonasi",
                [
                    "Industrial/ombor_A",
                    "Industrial/ishlab_chiqarish_sex",
                    "Residential/mahalla_4qavat_A",
                    "Food/choyxona_B",
                ],
                [
                    ("Ishlab chiqarish sexi", "sanoat", 0, 30),
                    ("Janubi-sharqiy ombor bazasi", "ombor", 140, 130),
                    ("Choyxona 'Ishchi'", "choyxona", -140, -140),
                ],
            ),
        ),
        (
            (5, 0),
            (
                "Janubi-sharqiy darvoza mahallasi",
                [
                    "Residential/mahalla_5qavat_C",
                    "Residential/mahalla_4qavat_C",
                    "Parks/mahalla_bog_i",
                    "Commercial/minimarket_24_7_A",
                ],
                [
                    ("Janubi-sharqiy darvoza mahallasi", "mahalla", 0, -20),
                    ("Mahalla bog'i", "mahalla_bog_i", 130, 100),
                    ("Minimarket 24/7", "minimarket", -140, 140),
                ],
            ),
        ),
    ]
)

# Talab qilingan joylar mavjudligini tekshirish uchun.
REQUIRED_PLACE_TYPES = {
    "markaziy_maydon": "Markaziy maydon",
    "hokimlik": "Hokimlik",
    "drama_teatri": "Drama teatri",
    "kutubxona": "Kutubxona",
    "muzey": "O'lkashunoslik muzeyi",
    "gulistonland": "Gulistonland",
    "bozor": "Markaziy bozor",
    "osh_rastasi": "Osh rastalari",
    "somsa_rastasi": "Somsa rastalari",
    "lagmon_rastasi": "Lag'mon rastalari",
    "dostlik_bogi": "O'zbekiston–Xitoy do'stlik bog'i",
    "shifoxona": "Shifoxona",
    "ypx": "Ichki ishlar bo'limi (YPX)",
    "universitet": "Universitet",
    "maktab": "Maktab",
    "avtovokzal": "Avtovokzal",
    "zapravka": "Zapravka",
    "mahalla": "Mahalla",
    "minimarket": "Minimarket 24/7",
    "avtosalon": "Avtosalon",
    "avtoservis": "Avtoservis",
    "kiyim_dokoni": "Kiyim do'koni",
    "choyxona": "Choyxona",
}


def center_of(gx: int, gz: int) -> tuple[int, int]:
    """Chunk markazi (dunyo koordinatasi)."""
    return ORIGIN + gx * CHUNK_SIZE + CHUNK_SIZE // 2, ORIGIN + gz * CHUNK_SIZE + CHUNK_SIZE // 2


def origin_of(gx: int, gz: int) -> tuple[int, int]:
    """Chunk burchagi (dunyo koordinatasi)."""
    return ORIGIN + gx * CHUNK_SIZE, ORIGIN + gz * CHUNK_SIZE


def number(value: float):
    """Butun sonlarni int, kasrlarni 2 xona bilan qaytaradi."""
    rounded = round(float(value), 2)
    return int(rounded) if rounded.is_integer() else rounded


def validate_layout() -> None:
    expected = {(gx, gz) for gx in range(GRID) for gz in range(GRID)}
    actual = set(CHUNKS.keys())
    if actual != expected:
        raise SystemExit(
            "Xato: chunklar to'plami 6x6 to'rga mos emas. Yetishmaydi: %s, ortiqcha: %s"
            % (sorted(expected - actual), sorted(actual - expected))
        )

    for (gx, gz), (district, prefabs, places) in CHUNKS.items():
        if not prefabs:
            raise SystemExit("Xato: chunk_%d_%d prefablar ro'yxati bo'sh." % (gx, gz))
        if not places:
            raise SystemExit("Xato: chunk_%d_%d joylar ro'yxati bo'sh." % (gx, gz))
        for prefab in prefabs:
            if not prefab or "/" not in prefab:
                raise SystemExit("Xato: chunk_%d_%d noto'g'ri prefab nomi: %r" % (gx, gz, prefab))
        for name, place_type, dx, dz in places:
            if abs(dx) > MIN_HALF_EXTENT or abs(dz) > MIN_HALF_EXTENT:
                raise SystemExit(
                    "Xato: '%s' joyi chunk_%d_%d markazidan juda uzoqda (dx=%s, dz=%s)."
                    % (name, gx, gz, dx, dz)
                )

    found_types = {place[1] for _, (_, _, places) in CHUNKS.items() for place in places}
    missing = sorted(set(REQUIRED_PLACE_TYPES) - found_types)
    if missing:
        raise SystemExit("Xato: talab qilingan joy turlari yo'q: %s" % ", ".join(missing))

    # Prefablar ro'yxatida barcha modullar Categories/name ko'rinishida bo'lishi kerak.
    known_categories = {
        "Residential",
        "Parks",
        "Commercial",
        "Education",
        "Service",
        "Food",
        "Industrial",
        "Healthcare",
        "Civic",
        "Culture",
        "Market",
        "Transport",
    }
    for (gx, gz), (_, prefabs, _) in CHUNKS.items():
        for prefab in prefabs:
            category = prefab.split("/", 1)[0]
            if category not in known_categories:
                raise SystemExit("Xato: chunk_%d_%d noma'lum prefab kategoriyasi: %s" % (gx, gz, prefab))

    for position in SCENE_CHUNKS:
        if position not in CHUNKS:
            raise SystemExit("Xato: SCENE_CHUNKS dagi %s kaliti mavjud chunk emas." % (position,))


def build_json() -> dict:
    chunks = []
    for (gx, gz), (district, prefabs, places) in CHUNKS.items():
        center_x, center_z = center_of(gx, gz)
        origin_x, origin_z = origin_of(gx, gz)
        chunk_id = "chunk_%d_%d" % (gx, gz)
        scene_name = SCENE_CHUNKS.get((gx, gz), "")
        prefab_path = "" if scene_name else "World/Chunks/%s" % chunk_id

        chunks.append(
            OrderedDict(
                [
                    ("id", chunk_id),
                    ("gridX", gx),
                    ("gridZ", gz),
                    ("originX", origin_x),
                    ("originZ", origin_z),
                    ("centerX", center_x),
                    ("centerZ", center_z),
                    ("district", district),
                    ("enabled", True),
                    ("prefabPath", prefab_path),
                    ("sceneName", scene_name),
                    ("prefabs", list(prefabs)),
                    (
                        "places",
                        [
                            OrderedDict(
                                [
                                    ("name", name),
                                    ("type", place_type),
                                    ("x", number(center_x + dx)),
                                    ("z", number(center_z + dz)),
                                ]
                            )
                            for name, place_type, dx, dz in places
                        ],
                    ),
                ]
            )
        )

    return OrderedDict(
        [
            ("worldName", WORLD_NAME),
            ("version", 1),
            ("worldSizeMeters", WORLD_SIZE),
            ("chunkSizeMeters", CHUNK_SIZE),
            ("gridWidth", GRID),
            ("gridHeight", GRID),
            ("originX", ORIGIN),
            ("originZ", ORIGIN),
            ("chunks", chunks),
        ]
    )


def build_map_doc(config: dict) -> str:
    chunks_by_grid = {(chunk["gridX"], chunk["gridZ"]): chunk for chunk in config["chunks"]}
    lines: list[str] = []

    lines.append("# Guliston RP — 3 km x 3 km xarita va chunk jadvali")
    lines.append("")
    lines.append("> Bu fayl `Tools/generate_world_layout.py` skripti tomonidan yaratiladi. Qo'lda tahrirlamang; manbani o'zgartirib, skriptni qayta ishga tushiring.")
    lines.append("")
    lines.append("Runtime konfiguratsiya: `Assets/Resources/World/guliston_world.json`.")
    lines.append("")
    lines.append("## Asosiy parametrlar")
    lines.append("")
    lines.append("| Parametr | Qiymat |")
    lines.append("|---|---|")
    lines.append("| Dunyo o'lchami | 3000 m x 3000 m |")
    lines.append("| Chunk o'lchami | 500 m x 500 m |")
    lines.append("| To'r | 6 x 6 = 36 chunk |")
    lines.append("| Dunyo markazi | (0; 0) |")
    lines.append("| Janubi-g'arbiy burchak | (-1500; -1500) |")
    lines.append("| Shimoli-sharqiy burchak | (+1500; +1500) |")
    lines.append("| O'qlar | X: g'arbdan sharqqa, Z: janubdan shimolga, Y: balandlik |")
    lines.append("| Chunk oralig'i | 500 m (Chebyshev masofasi bo'yicha) |")
    lines.append("| Standart ko'rinish radiusi | 800 m -> 2 halqa -> 5 x 5 = 25 chunk (chekka yaqinida kamroq) |")
    lines.append("")
    lines.append("Chunk `(gx, gz)` ning boshlang'ich nuqtasi (pivot):")
    lines.append("")
    lines.append("```text")
    lines.append("originX = -1500 + gx * 500")
    lines.append("originZ = -1500 + gz * 500")
    lines.append("centerX = originX + 250")
    lines.append("centerZ = originZ + 250")
    lines.append("```")
    lines.append("")
    lines.append("## Shimolga yo'naltirilgan 6 x 6 sxema")
    lines.append("")
    lines.append("Yuqori qator — shimol (`gz = 5`), chap ustun — g'arb (`gx = 0`). Katakda chunk ID va uning birinchi diqqatga sazovor joyi yozilgan.")
    lines.append("")
    lines.append("| | gx=0 | gx=1 | gx=2 | gx=3 | gx=4 | gx=5 |")
    lines.append("|---|---|---|---|---|---|---|")
    for gz in range(GRID - 1, -1, -1):
        cells = []
        for gx in range(GRID):
            chunk = chunks_by_grid[(gx, gz)]
            first_place = chunk["places"][0]["name"] if chunk["places"] else "—"
            cells.append("**%s**<br>%s" % (chunk["id"], first_place))
        lines.append("| **gz=%d** | %s |" % (gz, " | ".join(cells)))
    lines.append("")
    lines.append("## Barcha 36 chunk: koordinatalar va yuklash manbasi")
    lines.append("")
    lines.append("| Chunk | (gx, gz) | Boshlanish (x, z) | Markaz (x, z) | Hudud | `prefabPath` (Resources ichida) | `enabled` |")
    lines.append("|---|---|---|---|---|---|---|")
    for gz in range(GRID - 1, -1, -1):
        for gx in range(GRID):
            chunk = chunks_by_grid[(gx, gz)]
            lines.append(
                "| `%s` | (%d, %d) | (%d, %d) | (%d, %d) | %s | `%s` | %s |"
                % (
                    chunk["id"],
                    chunk["gridX"],
                    chunk["gridZ"],
                    chunk["originX"],
                    chunk["originZ"],
                    chunk["centerX"],
                    chunk["centerZ"],
                    chunk["district"],
                    chunk["prefabPath"],
                    "true" if chunk["enabled"] else "false",
                )
            )
    lines.append("")
    lines.append("## Chunk tarkibi: prefablar ro'yxati va joylar")
    lines.append("")
    lines.append("`prefabs` — chunk prefabiga yig'iladigan modulli prefablar (manba: `Assets/Prefabs/<nom>.prefab`). `Joylar` — keyingi bosqichlar uchun dunyo koordinatalari (x; z).")
    lines.append("")
    for gz in range(GRID - 1, -1, -1):
        for gx in range(GRID):
            chunk = chunks_by_grid[(gx, gz)]
            lines.append("### %s — %s" % (chunk["id"], chunk["district"]))
            lines.append("")
            lines.append("- Koordinata: `(gx=%d, gz=%d)`, boshlanish `(%d; %d)`, markaz `(%d; %d)`."
                         % (chunk["gridX"], chunk["gridZ"], chunk["originX"], chunk["originZ"], chunk["centerX"], chunk["centerZ"]))
            lines.append("- Chunk prefabi: `Resources/%s`" % chunk["prefabPath"])
            lines.append("- Prefablar:")
            for prefab in chunk["prefabs"]:
                lines.append("  - `%s`" % prefab)
            lines.append("- Joylar:")
            for place in chunk["places"]:
                lines.append("  - %s — `%s` — `(%s; %s)`" % (place["name"], place["type"], number(place["x"]), number(place["z"])))
            lines.append("")
    lines.append("## Talab qilingan asosiy joylar")
    lines.append("")
    lines.append("| Joy | Turi | Chunk | Koordinata (x; z) |")
    lines.append("|---|---|---|---|")
    for place_type, title in REQUIRED_PLACE_TYPES.items():
        matches = []
        for gz in range(GRID - 1, -1, -1):
            for gx in range(GRID):
                chunk = chunks_by_grid[(gx, gz)]
                for place in chunk["places"]:
                    if place["type"] == place_type:
                        matches.append((chunk["id"], place))
        if not matches:
            continue
        # Ba'zi turlar (maktab, zapravka, mahalla, choyxona, minimarket) ko'p uchraydi:
        # jadvalda barcha nuqtalarni bitta qatorda ko'rsatamiz.
        chunk_list = ", ".join("`%s`" % chunk_id for chunk_id, _ in matches)
        point_list = "; ".join("(%s; %s)" % (number(place["x"]), number(place["z"])) for _, place in matches)
        lines.append("| %s | `%s` | %s | %s |" % (title, place_type, chunk_list, point_list))
    lines.append("")
    return "\n".join(lines)


def main() -> None:
    validate_layout()
    config = build_json()

    JSON_PATH.parent.mkdir(parents=True, exist_ok=True)
    MAP_DOC_PATH.parent.mkdir(parents=True, exist_ok=True)

    JSON_PATH.write_text(json.dumps(config, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    MAP_DOC_PATH.write_text(build_map_doc(config), encoding="utf-8")

    all_prefabs = Counter(
        prefab for chunk in config["chunks"] for prefab in chunk["prefabs"]
    )
    all_places = [place for chunk in config["chunks"] for place in chunk["places"]]
    missing = sorted(set(REQUIRED_PLACE_TYPES) - {place["type"] for place in all_places})

    print("Yozildi: %s (%d chunk)" % (JSON_PATH.relative_to(ROOT), len(config["chunks"])))
    print("Yozildi: %s" % MAP_DOC_PATH.relative_to(ROOT))
    print("Joylar: %d ta; noyob modul prefablari: %d ta" % (len(all_places), len(all_prefabs)))
    print("Talab qilingan turlar yetishmaydi: %s" % (", ".join(missing) if missing else "yo'q"))


if __name__ == "__main__":
    main()
