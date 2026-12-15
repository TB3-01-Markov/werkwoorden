"""Writes src/Werkwoorden.Web/Resources/SharedResource*.resx from tools/i18n/strings.json.

strings.json is the single place to edit interface texts: key -> {en, nl, fr, de, es, ru, uk}.
English is the neutral resource (also the fallback). A test checks that the .resx files match.

Usage (from the repository root):  python3 tools/i18n/gen-resx.py
"""
import json
import os
from xml.sax.saxutils import escape

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
HEAD = """<?xml version="1.0" encoding="utf-8"?>
<root>
  <resheader name="resmimetype"><value>text/microsoft-resx</value></resheader>
  <resheader name="version"><value>2.0</value></resheader>
  <resheader name="reader"><value>System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>
  <resheader name="writer"><value>System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>
"""

strings = json.load(open(os.path.join(ROOT, "tools", "i18n", "strings.json"), encoding="utf-8"))
# The languages come from the texts themselves (the C# list is Werkwoorden.Domain.Languages; a test keeps them equal).
LANGS = list(next(iter(strings.values())).keys())
out = os.path.join(ROOT, "src", "Werkwoorden.Web", "Resources")
for lang in LANGS:
    missing = [k for k, v in strings.items() if not v.get(lang, "").strip()]
    if missing:
        raise SystemExit(f"{lang}: missing text for {', '.join(missing)}")
    name = "SharedResource.resx" if lang == "en" else f"SharedResource.{lang}.resx"
    with open(os.path.join(out, name), "w", encoding="utf-8") as fh:
        fh.write(HEAD)
        for key in sorted(strings):
            fh.write(f'  <data name="{key}" xml:space="preserve"><value>{escape(strings[key][lang])}</value></data>\n')
        fh.write("</root>\n")
print(f"{len(strings)} keys written for {len(LANGS)} languages")
