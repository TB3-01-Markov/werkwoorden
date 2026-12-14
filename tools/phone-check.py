# Checks every MVP page at 360 px: no horizontal scrolling, touch targets >= 44 px, no JS errors.
# Usage: run the site on http://localhost:5199, then: python3 tools/phone-check.py (needs: pip install playwright, Chrome).
import sys, json
from playwright.sync_api import sync_playwright
base = "http://localhost:5199"
pages = ["/", "/oefenen", "/kaarten?thema=beweging", "/kiezen?thema=beweging&seed=3", "/invullen?thema=beweging",
         "/werkwoorden", "/werkwoorden/lopen", "/uitleg", "/uitleg/kofschip", "/over", "/nope"]
with sync_playwright() as p:
    b = p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--no-sandbox"])
    ctx = b.new_context(viewport={"width": 360, "height": 740}, device_scale_factor=1, is_mobile=True, has_touch=True)
    pg = ctx.new_page()
    errors = []
    pg.on("pageerror", lambda e: errors.append(str(e)))
    for path in pages:
        pg.goto(base + path, wait_until="networkidle")
        pg.wait_for_timeout(600)
        r = pg.evaluate("""() => {
          const over = document.documentElement.scrollWidth - document.documentElement.clientWidth;
          const small = [...document.querySelectorAll('button, a.btn, .option, .verb-card-face, .theme-row, input[type=checkbox]')]
            .filter(e => e.offsetParent !== null)
            .map(e => { const r = e.getBoundingClientRect(); return {t: (e.textContent||e.id||e.className).trim().slice(0,30), w: Math.round(r.width), h: Math.round(r.height)} })
            .filter(x => x.h < 44 && x.h > 0);
          return {over, small: small.slice(0,6)};
        }""")
        name = path.strip("/").replace("/", "_").replace("?", "_").replace("&", "_").replace("=", "-") or "home"
        pg.screenshot(path=f"/tmp/werkwoorden-shots-{name}.png", full_page=False)
        print(path, "overflow:", r["over"], "small:", r["small"])
    print("js errors:", errors[:3])
    b.close()
