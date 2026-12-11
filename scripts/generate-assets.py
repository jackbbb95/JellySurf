#!/usr/bin/env python3
"""Generate Criterion / Saul Bass-inspired broadcast-print JPG artwork for JellySurf."""

from __future__ import annotations

import html
import subprocess
import sys
import tempfile
from pathlib import Path

CHROME_BIN = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
ROOT_DIR = Path(__file__).resolve().parent.parent
ASSETS_DIR = ROOT_DIR / "Jellyfin.Plugin.JellySurf" / "Resources" / "assets"

GRAIN_SVG = """
<svg class="grain" viewBox="0 0 400 400" preserveAspectRatio="none" xmlns="http://www.w3.org/2000/svg" aria-hidden="true">
  <filter id="printGrain">
    <feTurbulence type="fractalNoise" baseFrequency="0.82" numOctaves="3" stitchTiles="stitch"/>
    <feColorMatrix type="saturate" values="0"/>
  </filter>
  <rect width="100%" height="100%" filter="url(#printGrain)"/>
</svg>
"""

POSTERS = [
    {
        "filename": "movies-watched.jpg",
        "bg": "linear-gradient(155deg, #2b1608 0%, #43210a 52%, #592c0c 100%)",
        "accent": "#f5b041",
        "title_color": "#fff3d6",
        "subtitle_color": "rgba(255, 243, 214, 0.78)",
        "pill_bg": "rgba(245, 176, 65, 0.16)",
        "pill_border": "rgba(245, 176, 65, 0.45)",
        "channel": "CH 01",
        "title_lines": ("Watched", "Movies"),
        "subtitle": "Comfort rewatches from your library",
        "svg": """
        <svg width="430" height="430" viewBox="0 0 430 430" fill="none" xmlns="http://www.w3.org/2000/svg">
          <!-- Subtle concentric print rings -->
          <circle cx="215" cy="215" r="196" stroke="#f5b041" stroke-width="2" stroke-opacity="0.22" stroke-dasharray="10 10"/>
          <!-- Sweeping circular replay arc -->
          <path d="M 80 156 A 148 148 0 1 1 74 264" stroke="#f5b041" stroke-width="18" stroke-linecap="round"/>
          <!-- Bold geometric replay arrowhead -->
          <polygon points="44,186 78,116 122,170" fill="#f5b041"/>
          <!-- Stylized 35mm film reel inner disc -->
          <circle cx="215" cy="215" r="94" fill="#fff3d6" fill-opacity="0.12" stroke="#fff3d6" stroke-width="5"/>
          <!-- 4 symmetrical reel cutouts -->
          <circle cx="215" cy="153" r="16" fill="#3a1c09" stroke="#f5b041" stroke-width="4"/>
          <circle cx="215" cy="277" r="16" fill="#3a1c09" stroke="#f5b041" stroke-width="4"/>
          <circle cx="153" cy="215" r="16" fill="#3a1c09" stroke="#f5b041" stroke-width="4"/>
          <circle cx="277" cy="215" r="16" fill="#3a1c09" stroke="#f5b041" stroke-width="4"/>
          <!-- Center hub & bold play triangle -->
          <circle cx="215" cy="215" r="42" fill="#fff3d6"/>
          <polygon points="202,193 240,215 202,237" fill="#3a1c09"/>
        </svg>
        """,
    },
    {
        "filename": "movies-all.jpg",
        "bg": "linear-gradient(155deg, #081f38 0%, #0b3157 52%, #0f4473 100%)",
        "accent": "#32c5ff",
        "title_color": "#ffffff",
        "subtitle_color": "rgba(224, 244, 255, 0.78)",
        "pill_bg": "rgba(50, 197, 255, 0.16)",
        "pill_border": "rgba(50, 197, 255, 0.48)",
        "channel": "CH 02",
        "title_lines": ("Random", "Movie"),
        "subtitle": "Anything in your movie library",
        "svg": """
        <svg width="440" height="430" viewBox="0 0 440 430" fill="none" xmlns="http://www.w3.org/2000/svg">
          <defs>
            <clipPath id="slateTopClip">
              <rect x="64" y="96" width="312" height="54" rx="8"/>
            </clipPath>
          </defs>
          <!-- Subtle architectural frame -->
          <rect x="34" y="34" width="372" height="362" rx="22" stroke="#32c5ff" stroke-width="2" stroke-opacity="0.2"/>
          <!-- Angled top clapper arm -->
          <g transform="rotate(-11 64 146)">
            <rect x="64" y="96" width="312" height="54" rx="8" fill="#ffffff"/>
            <g clip-path="url(#slateTopClip)">
              <polygon points="80,96 124,96 92,150 48,150" fill="#0b3157"/>
              <polygon points="154,96 198,96 166,150 122,150" fill="#0b3157"/>
              <polygon points="228,96 272,96 240,150 196,150" fill="#0b3157"/>
              <polygon points="302,96 346,96 314,150 270,150" fill="#0b3157"/>
            </g>
          </g>
          <!-- Main slate body -->
          <rect x="64" y="160" width="312" height="206" rx="14" fill="#07192e" stroke="#32c5ff" stroke-width="6"/>
          <!-- Top hinge bar with bold stripes -->
          <rect x="64" y="160" width="312" height="42" rx="6" fill="#32c5ff"/>
          <polygon points="104,160 144,160 116,202 76,202" fill="#081f38"/>
          <polygon points="184,160 224,160 196,202 156,202" fill="#081f38"/>
          <polygon points="264,160 304,160 276,202 236,202" fill="#081f38"/>
          <!-- Hinge rivet -->
          <circle cx="84" cy="181" r="7" fill="#ffffff"/>
          <!-- Oversized crisp intersecting shuffle arrows inside slate -->
          <path d="M122 252 H178 L244 322 H296" stroke="#ffffff" stroke-width="16" stroke-linecap="round" stroke-linejoin="round"/>
          <polygon points="288,298 330,322 288,346" fill="#ffffff"/>
          <path d="M122 322 H178 L204 294" stroke="#32c5ff" stroke-width="16" stroke-linecap="round" stroke-linejoin="round"/>
          <path d="M226 270 L244 252 H296" stroke="#32c5ff" stroke-width="16" stroke-linecap="round" stroke-linejoin="round"/>
          <polygon points="288,228 330,252 288,276" fill="#32c5ff"/>
        </svg>
        """,
    },
    {
        "filename": "movies-unwatched.jpg",
        "bg": "linear-gradient(155deg, #072620 0%, #0a3c32 52%, #0d4f43 100%)",
        "accent": "#3ae3b8",
        "title_color": "#ffffff",
        "subtitle_color": "rgba(218, 255, 245, 0.78)",
        "pill_bg": "rgba(58, 227, 184, 0.16)",
        "pill_border": "rgba(58, 227, 184, 0.45)",
        "channel": "CH 03",
        "title_lines": ("Unwatched", "Movies"),
        "subtitle": "Something you haven't seen yet",
        "svg": """
        <svg width="430" height="430" viewBox="0 0 430 430" fill="none" xmlns="http://www.w3.org/2000/svg">
          <!-- Dramatic geometric cinema spotlight beam -->
          <polygon points="215,36 392,384 38,384" fill="#3ae3b8" fill-opacity="0.16"/>
          <polygon points="215,36 326,384 104,384" fill="#3ae3b8" fill-opacity="0.14"/>
          <!-- Spotlight projector housing at apex -->
          <rect x="193" y="24" width="44" height="24" rx="6" fill="#3ae3b8"/>
          <!-- Parted geometric curtain arcs -->
          <path d="M32 62 C 118 112, 128 242, 46 372 L 32 372 Z" fill="#061e19" stroke="#3ae3b8" stroke-width="4" stroke-opacity="0.55"/>
          <path d="M398 62 C 312 112, 302 242, 384 372 L 398 372 Z" fill="#061e19" stroke="#3ae3b8" stroke-width="4" stroke-opacity="0.55"/>
          <!-- Illuminated stage ring -->
          <circle cx="215" cy="242" r="96" fill="#072620" stroke="#3ae3b8" stroke-width="5"/>
          <circle cx="215" cy="242" r="122" stroke="#ffe082" stroke-width="2" stroke-opacity="0.4" stroke-dasharray="8 8"/>
          <!-- Crisp 4-point discovery star -->
          <path d="M215 154 L237 220 L303 242 L237 264 L215 330 L193 264 L127 242 L193 220 Z" fill="#ffe082"/>
          <circle cx="215" cy="242" r="18" fill="#072620"/>
        </svg>
        """,
    },
    {
        "filename": "episodes-all.jpg",
        "bg": "linear-gradient(155deg, #1a0f36 0%, #2a1654 52%, #381d70 100%)",
        "accent": "#b388ff",
        "title_color": "#ffffff",
        "subtitle_color": "rgba(235, 226, 255, 0.78)",
        "pill_bg": "rgba(179, 136, 255, 0.16)",
        "pill_border": "rgba(179, 136, 255, 0.45)",
        "channel": "CH 04",
        "title_lines": ("Random", "Episode"),
        "subtitle": "Drop into a show mid-run",
        "svg": """
        <svg width="440" height="430" viewBox="0 0 440 430" fill="none" xmlns="http://www.w3.org/2000/svg">
          <defs>
            <clipPath id="tvScreenClip">
              <rect x="78" y="156" width="246" height="196" rx="18"/>
            </clipPath>
          </defs>
          <!-- Bold broadcast signal arcs above -->
          <path d="M138 92 A 116 116 0 0 1 302 92" stroke="#32c5ff" stroke-width="9" stroke-linecap="round"/>
          <path d="M168 118 A 74 74 0 0 1 272 118" stroke="#ffd166" stroke-width="9" stroke-linecap="round"/>
          <!-- Retro-modern TV antenna V -->
          <path d="M172 104 L220 138 L268 104" stroke="#b388ff" stroke-width="8" stroke-linecap="round" stroke-linejoin="round"/>
          <!-- TV chassis -->
          <rect x="52" y="138" width="336" height="232" rx="28" fill="#140b29" stroke="#b388ff" stroke-width="7"/>
          <!-- SMPTE-inspired geometric color bars inside screen -->
          <g clip-path="url(#tvScreenClip)">
            <rect x="78" y="156" width="50" height="148" fill="#e6e8ef"/>
            <rect x="128" y="156" width="49" height="148" fill="#ffd166"/>
            <rect x="177" y="156" width="49" height="148" fill="#32c5ff"/>
            <rect x="226" y="156" width="49" height="148" fill="#3ae3b8"/>
            <rect x="275" y="156" width="49" height="148" fill="#b388ff"/>
            <!-- Lower SMPTE step band -->
            <rect x="78" y="304" width="82" height="48" fill="#1a0f36"/>
            <rect x="160" y="304" width="82" height="48" fill="#ff6b6b"/>
            <rect x="242" y="304" width="82" height="48" fill="#0f4473"/>
            <!-- Bold centered play badge -->
            <circle cx="201" cy="242" r="40" fill="#140b29" fill-opacity="0.88" stroke="#ffffff" stroke-width="4"/>
            <polygon points="189,224 223,242 189,260" fill="#ffffff"/>
          </g>
          <!-- Right control column: rotary dials & speaker grille -->
          <circle cx="352" cy="194" r="16" fill="#ffd166"/>
          <line x1="352" y1="194" x2="362" y2="184" stroke="#140b29" stroke-width="4" stroke-linecap="round"/>
          <circle cx="352" cy="246" r="16" fill="#32c5ff"/>
          <line x1="352" y1="246" x2="342" y2="236" stroke="#140b29" stroke-width="4" stroke-linecap="round"/>
          <line x1="338" y1="292" x2="366" y2="292" stroke="#b388ff" stroke-width="5" stroke-linecap="round"/>
          <line x1="338" y1="310" x2="366" y2="310" stroke="#b388ff" stroke-width="5" stroke-linecap="round"/>
          <line x1="338" y1="328" x2="366" y2="328" stroke="#b388ff" stroke-width="5" stroke-linecap="round"/>
        </svg>
        """,
    },
    {
        "filename": "both-all.jpg",
        "bg": "linear-gradient(155deg, #2d0d17 0%, #481423 52%, #631b30 100%)",
        "accent": "#ff6b6b",
        "title_color": "#ffffff",
        "subtitle_color": "rgba(255, 230, 234, 0.8)",
        "pill_bg": "rgba(255, 107, 107, 0.16)",
        "pill_border": "rgba(255, 107, 107, 0.48)",
        "channel": "CH 05",
        "title_lines": ("Surf", "Anything"),
        "subtitle": "Movies and TV shows mixed",
        "svg": """
        <svg width="440" height="430" viewBox="0 0 440 430" fill="none" xmlns="http://www.w3.org/2000/svg">
          <defs>
            <clipPath id="frontFrameClip">
              <rect x="64" y="138" width="244" height="222" rx="22"/>
            </clipPath>
          </defs>
          <!-- Back channel frame (Cyan/Gold accent) -->
          <rect x="132" y="54" width="244" height="222" rx="22" fill="#3d1120" stroke="#ffd166" stroke-width="7"/>
          <path d="M168 118 C 204 82, 240 82, 276 118 C 304 146, 332 146, 356 126"
                stroke="#32c5ff" stroke-width="11" stroke-linecap="round" stroke-opacity="0.85"/>
          <!-- Front overlapping channel frame -->
          <rect x="64" y="138" width="244" height="222" rx="22" fill="#230912" stroke="#ff6b6b" stroke-width="7"/>
          <!-- Layered diagonal surf waves clipped cleanly inside front frame -->
          <g clip-path="url(#frontFrameClip)">
            <path d="M40 246 C 102 198, 152 198, 202 246 C 252 294, 300 294, 344 246 L 344 380 L 40 380 Z"
                  fill="#ff6b6b" fill-opacity="0.92"/>
            <path d="M40 286 C 102 238, 152 238, 202 286 C 252 334, 300 334, 344 286 L 344 380 L 40 380 Z"
                  fill="#ffd166" fill-opacity="0.92"/>
            <path d="M40 326 C 102 282, 152 282, 202 326 C 252 368, 300 368, 344 326 L 344 380 L 40 380 Z"
                  fill="#32c5ff" fill-opacity="0.95"/>
          </g>
          <!-- Crisp centered dual play / wave crest badge -->
          <circle cx="186" cy="204" r="34" fill="#ffffff"/>
          <polygon points="175,187 205,204 175,221" fill="#2d0d17"/>
        </svg>
        """,
    },
]


GENRE_POSTERS = [
    (
        "movies-comedy", "Comedy", "CH 06", "#ffe066",
        "linear-gradient(155deg, #26210a 0%, #3f3710 52%, #5c5016 100%)",
        "Comfort laughs on tap",
        """
        <svg width="400" height="400" viewBox="0 0 400 400" fill="none" xmlns="http://www.w3.org/2000/svg">
          <circle cx="200" cy="200" r="186" stroke="#ffe066" stroke-width="2" stroke-opacity="0.25" stroke-dasharray="10 10"/>
          <circle cx="200" cy="200" r="136" stroke="#ffe066" stroke-width="16"/>
          <circle cx="158" cy="176" r="18" fill="#ffe066"/>
          <circle cx="242" cy="176" r="18" fill="#ffe066"/>
          <path d="M132 226 C 164 276, 236 276, 268 226" stroke="#ffe066" stroke-width="16" stroke-linecap="round"/>
        </svg>
        """,
    ),
    (
        "movies-action", "Action", "CH 07", "#ff8a3d",
        "linear-gradient(155deg, #2a1305 0%, #4c230a 52%, #6d330f 100%)",
        "Explosions, no plot required",
        """
        <svg width="400" height="400" viewBox="0 0 400 400" fill="none" xmlns="http://www.w3.org/2000/svg">
          <circle cx="200" cy="200" r="186" stroke="#ff8a3d" stroke-width="2" stroke-opacity="0.25" stroke-dasharray="10 10"/>
          <path d="M226 40 L116 220 H194 L168 360 L290 172 H206 Z" fill="#ff8a3d"/>
          <path d="M60 92 L118 128" stroke="#ff8a3d" stroke-width="12" stroke-linecap="round"/>
          <path d="M44 176 L112 186" stroke="#ff8a3d" stroke-width="12" stroke-linecap="round"/>
          <path d="M68 262 L128 236" stroke="#ff8a3d" stroke-width="12" stroke-linecap="round"/>
        </svg>
        """,
    ),
    (
        "movies-scifi", "Sci-Fi", "CH 08", "#6ec6ff",
        "linear-gradient(155deg, #08122e 0%, #0e1d4a 52%, #152b66 100%)",
        "Tomorrow's problems, tonight",
        """
        <svg width="400" height="400" viewBox="0 0 400 400" fill="none" xmlns="http://www.w3.org/2000/svg">
          <circle cx="200" cy="200" r="186" stroke="#6ec6ff" stroke-width="2" stroke-opacity="0.25" stroke-dasharray="10 10"/>
          <circle cx="200" cy="200" r="98" fill="#6ec6ff" fill-opacity="0.18" stroke="#6ec6ff" stroke-width="8"/>
          <path d="M64 250 C 128 300, 272 300, 336 250" stroke="#6ec6ff" stroke-width="10" stroke-linecap="round" stroke-opacity="0.75"/>
          <ellipse cx="200" cy="200" rx="166" ry="54" transform="rotate(-24 200 200)" stroke="#6ec6ff" stroke-width="8"/>
          <circle cx="334" cy="140" r="14" fill="#6ec6ff"/>
          <circle cx="86" cy="78" r="8" fill="#6ec6ff"/>
          <circle cx="312" cy="328" r="6" fill="#6ec6ff"/>
        </svg>
        """,
    ),
    (
        "movies-horror", "Horror", "CH 09", "#9ad93c",
        "linear-gradient(155deg, #0b150a 0%, #16240f 52%, #213617 100%)",
        "Watch through your fingers",
        """
        <svg width="400" height="400" viewBox="0 0 400 400" fill="none" xmlns="http://www.w3.org/2000/svg">
          <circle cx="200" cy="200" r="186" stroke="#9ad93c" stroke-width="2" stroke-opacity="0.25" stroke-dasharray="10 10"/>
          <path d="M36 200 C 118 84, 282 84, 364 200 C 282 316, 118 316, 36 200 Z" stroke="#9ad93c" stroke-width="12"/>
          <circle cx="200" cy="200" r="60" fill="#9ad93c"/>
          <circle cx="200" cy="200" r="24" fill="#0b150a"/>
          <path d="M72 56 L128 120" stroke="#9ad93c" stroke-width="10" stroke-linecap="round" stroke-opacity="0.7"/>
          <path d="M112 40 L152 92" stroke="#9ad93c" stroke-width="6" stroke-linecap="round" stroke-opacity="0.5"/>
        </svg>
        """,
    ),
    (
        "movies-thriller", "Thriller", "CH 10", "#ff5c8a",
        "linear-gradient(155deg, #24060f 0%, #3d0b1b 52%, #570f27 100%)",
        "Edge of the seat, always",
        """
        <svg width="400" height="400" viewBox="0 0 400 400" fill="none" xmlns="http://www.w3.org/2000/svg">
          <circle cx="200" cy="200" r="186" stroke="#ff5c8a" stroke-width="2" stroke-opacity="0.25" stroke-dasharray="10 10"/>
          <path d="M92 324 L300 76" stroke="#ff5c8a" stroke-width="26" stroke-linecap="round"/>
          <path d="M150 336 L336 124" stroke="#ff5c8a" stroke-width="8" stroke-linecap="round" stroke-opacity="0.5"/>
          <path d="M64 274 L140 336" stroke="#ff5c8a" stroke-width="8" stroke-linecap="round" stroke-opacity="0.5"/>
          <circle cx="268" cy="112" r="12" fill="#ffffff"/>
        </svg>
        """,
    ),
    (
        "movies-drama", "Drama", "CH 11", "#c9a7ff",
        "linear-gradient(155deg, #170a24 0%, #26113a 52%, #351951 100%)",
        "Feelings, but in widescreen",
        """
        <svg width="400" height="400" viewBox="0 0 400 400" fill="none" xmlns="http://www.w3.org/2000/svg">
          <circle cx="200" cy="200" r="186" stroke="#c9a7ff" stroke-width="2" stroke-opacity="0.25" stroke-dasharray="10 10"/>
          <path d="M200 52 C 284 156, 330 216, 330 260 A 130 130 0 0 1 70 260 C 70 216, 116 156, 200 52 Z"
                fill="#c9a7ff" fill-opacity="0.9"/>
          <path d="M152 274 C 176 240, 224 240, 248 274" stroke="#26113a" stroke-width="12" stroke-linecap="round"/>
          <circle cx="160" cy="222" r="12" fill="#26113a"/>
          <circle cx="240" cy="222" r="12" fill="#26113a"/>
        </svg>
        """,
    ),
]


def rgba(hex_color: str, alpha: float) -> str:
    value = hex_color.lstrip("#")
    red, green, blue = (int(value[i:i + 2], 16) for i in (0, 2, 4))
    return f"rgba({red}, {green}, {blue}, {alpha})"


for genre_key, genre_name, genre_channel, genre_accent, genre_bg, genre_subtitle, genre_svg in GENRE_POSTERS:
    POSTERS.append(
        {
            "filename": f"{genre_key}.jpg",
            "bg": genre_bg,
            "accent": genre_accent,
            "title_color": "#ffffff",
            "subtitle_color": rgba(genre_accent, 0.8),
            "pill_bg": rgba(genre_accent, 0.16),
            "pill_border": rgba(genre_accent, 0.48),
            "channel": genre_channel,
            "title_lines": ("Surf", genre_name),
            "subtitle": genre_subtitle,
            "svg": genre_svg,
        }
    )


def render_poster_html(spec: dict) -> str:
    line1 = html.escape(spec["title_lines"][0])
    line2 = html.escape(spec["title_lines"][1])
    subtitle = html.escape(spec["subtitle"])
    channel = html.escape(spec["channel"])

    return f"""<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8" />
<style>
  * {{ box-sizing: border-box; margin: 0; padding: 0; }}
  html, body {{
    width: 720px;
    height: 720px;
    overflow: hidden;
    position: relative;
    font-family: "Avenir Next", "Helvetica Neue", -apple-system, sans-serif;
    -webkit-font-smoothing: antialiased;
    background: {spec["bg"]};
    color: {spec["title_color"]};
  }}
  .grain {{
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
    opacity: 0.045;
    mix-blend-mode: overlay;
    pointer-events: none;
    z-index: 10;
  }}
  .canvas {{
    position: relative;
    z-index: 2;
    width: 720px;
    height: 720px;
    padding: 28px 32px 115px;
    display: flex;
    flex-direction: column;
    justify-content: space-between;
  }}
  .top-bar {{
    display: flex;
    align-items: center;
    justify-content: flex-start;
  }}
  .ch-pill {{
    display: inline-flex;
    align-items: center;
    padding: 8px 18px;
    border-radius: 999px;
    background: {spec["pill_bg"]};
    border: 2px solid {spec["pill_border"]};
    color: {spec["accent"]};
    font-size: 20px;
    font-weight: 800;
    letter-spacing: 0.12em;
    font-variant-numeric: tabular-nums;
    line-height: 1;
  }}
  .art-stage {{
    flex: 1;
    min-height: 360px;
    display: flex;
    align-items: center;
    justify-content: center;
    padding: 8px 0;
  }}
  .art-stage svg {{
    display: block;
    width: 380px;
    max-width: 100%;
    max-height: 360px;
    height: auto;
  }}
  .bottom {{
    display: flex;
    flex-direction: column;
    align-items: center;
    text-align: center;
    padding-top: 4px;
  }}
  .title {{
    font-size: 56px;
    font-weight: 800;
    line-height: 1.04;
    letter-spacing: -0.03em;
    color: {spec["title_color"]};
    white-space: nowrap;
  }}
</style>
</head>
<body>
  {GRAIN_SVG}
  <div class="canvas">
    <div class="top-bar">
      <div class="ch-pill">{channel}</div>
    </div>
    <div class="art-stage">
      {spec["svg"]}
    </div>
    <div class="bottom">
      <h1 class="title">{line1} {line2}</h1>
    </div>
  </div>
</body>
</html>
"""


def render_banner_html() -> str:
    return f"""<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8" />
<style>
  * {{ box-sizing: border-box; margin: 0; padding: 0; }}
  html, body {{
    width: 1280px;
    height: 720px;
    overflow: hidden;
    position: relative;
    font-family: "Avenir Next", "Helvetica Neue", -apple-system, sans-serif;
    -webkit-font-smoothing: antialiased;
    background: linear-gradient(135deg, #0b192e 0%, #123458 52%, #1c1e4a 100%);
    color: #ffffff;
  }}
  .grain {{
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
    opacity: 0.045;
    mix-blend-mode: overlay;
    pointer-events: none;
    z-index: 10;
  }}
  .right-art {{
    position: absolute;
    right: -85px;
    top: 0;
    width: 720px;
    height: 720px;
    z-index: 1;
    pointer-events: none;
  }}
  .canvas {{
    position: relative;
    z-index: 2;
    width: 1280px;
    height: 720px;
    padding: 84px 88px;
    display: flex;
    flex-direction: column;
    justify-content: center;
  }}
  .left-lockup {{
    max-width: 560px;
  }}
  .accent-bar {{
    width: 92px;
    height: 7px;
    border-radius: 4px;
    background: linear-gradient(90deg, #32c5ff 0%, #9b7bff 60%, #ff7369 100%);
    margin-bottom: 28px;
  }}
  .title {{
    font-size: 96px;
    font-weight: 800;
    line-height: 0.98;
    letter-spacing: -0.03em;
    color: #ffffff;
    margin-bottom: 22px;
  }}
  .subtitle {{
    font-size: 28px;
    font-weight: 500;
    line-height: 1.35;
    letter-spacing: -0.005em;
    color: rgba(226, 240, 255, 0.82);
  }}
</style>
</head>
<body>
  {GRAIN_SVG}
  <div class="right-art">
    <svg width="720" height="720" viewBox="0 0 720 720" fill="none" xmlns="http://www.w3.org/2000/svg">
      <!-- Outer broadcast signal arcs -->
      <circle cx="540" cy="360" r="320" stroke="#32c5ff" stroke-width="18" stroke-opacity="0.28"/>
      <circle cx="540" cy="360" r="256" stroke="#9b7bff" stroke-width="18" stroke-opacity="0.38"/>
      <circle cx="540" cy="360" r="192" stroke="#ff7369" stroke-width="18" stroke-opacity="0.48"/>
      <!-- Bold sweeping concentric surf wave paths -->
      <path d="M 110 360 C 205 220, 285 220, 380 360 C 475 500, 560 500, 660 360"
            stroke="#32c5ff" stroke-width="26" stroke-linecap="round"/>
      <path d="M 140 430 C 235 290, 315 290, 410 430 C 505 570, 590 570, 690 430"
            stroke="#9b7bff" stroke-width="22" stroke-linecap="round"/>
      <path d="M 160 290 C 255 150, 335 150, 430 290 C 525 430, 610 430, 710 290"
            stroke="#ff7369" stroke-width="18" stroke-linecap="round"/>
      <!-- Sharp vector play chevron accent -->
      <circle cx="540" cy="360" r="76" fill="#0b192e" stroke="#32c5ff" stroke-width="8"/>
      <polygon points="520,324 580,360 520,396" fill="#ffffff"/>
    </svg>
  </div>
  <div class="canvas">
    <div class="left-lockup">
      <div class="accent-bar"></div>
      <h1 class="title">JellySurf</h1>
      <p class="subtitle">Flip into a random movie or show, mid-stream.</p>
    </div>
  </div>
</body>
</html>
"""


def render_to_jpg(html_content: str, out_jpg: Path, width: int, height: int, tmp_dir: Path) -> None:
    stem = out_jpg.stem
    html_path = tmp_dir / f"{stem}.html"
    png_path = tmp_dir / f"{stem}.png"
    html_path.write_text(html_content, encoding="utf-8")

    subprocess.run(
        [
            CHROME_BIN,
            "--headless=new",
            "--disable-gpu",
            "--no-sandbox",
            f"--screenshot={png_path}",
            f"--window-size={width},{height}",
            "--force-device-scale-factor=1",
            "--hide-scrollbars",
            html_path.as_uri(),
        ],
        check=True,
        stdout=subprocess.DEVNULL,
        stderr=subprocess.DEVNULL,
    )

    subprocess.run(
        [
            "sips",
            "-s",
            "format",
            "jpeg",
            "-s",
            "formatOptions",
            "90",
            str(png_path),
            "--out",
            str(out_jpg),
        ],
        check=True,
        stdout=subprocess.DEVNULL,
        stderr=subprocess.DEVNULL,
    )


def main() -> int:
    if not Path(CHROME_BIN).exists():
        print(f"Error: Google Chrome not found at {CHROME_BIN}", file=sys.stderr)
        return 1

    ASSETS_DIR.mkdir(parents=True, exist_ok=True)

    with tempfile.TemporaryDirectory() as tmp:
        tmp_dir = Path(tmp)
        for spec in POSTERS:
            out_path = ASSETS_DIR / spec["filename"]
            render_to_jpg(render_poster_html(spec), out_path, 720, 720, tmp_dir)
            print(f"Generated {out_path.relative_to(ROOT_DIR)} ({out_path.stat().st_size} bytes)")

        banner_path = ASSETS_DIR / "channel-thumb.jpg"
        render_to_jpg(render_banner_html(), banner_path, 1280, 720, tmp_dir)
        print(f"Generated {banner_path.relative_to(ROOT_DIR)} ({banner_path.stat().st_size} bytes)")

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
