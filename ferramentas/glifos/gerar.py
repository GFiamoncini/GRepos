#!/usr/bin/env python3
"""Gera app/Assets/Fontes/GReposGlifos.ttf: os ícones da Segoe Fluent Icons para fora do Windows.

Cópia do ferramentas/glifos/gerar.py do GTerm, com os glifos do GRepos. A Segoe Fluent Icons só
existe no Windows e a licença dela não deixa levá-la junto com o app; sem ela, o Linux punha no
lugar o que achasse naquele código (com uma Nerd Font instalada, ícones de outra coisa). No lugar,
os mesmos desenhos da Fluent UI System Icons (MIT, da Microsoft, a família de onde a Segoe saiu),
cada um no código da Segoe que o app usa: com a GRepos Glifos depois da Segoe na FontFamily (o
recurso IconFont do Theme.axaml), o Windows continua com a Segoe e o resto do app não muda.

Os ícones de 20 da Fluent têm 2 de folga em volta; a Segoe ocupa o quadrado inteiro. Por isso cada
desenho cresce 20/16 a partir do centro, e o quadrado fica entre a linha de base e a altura da letra
(ascendente = 1 em, descendente = 0): um TextBlock da GRepos Glifos tem a mesma altura que o da Segoe.

Uso (precisa do fontTools):
    python3 -m venv /tmp/fonttools && /tmp/fonttools/bin/pip install fonttools
    /tmp/fonttools/bin/python ferramentas/glifos/gerar.py

Glifo novo no app: acrescente o código e o nome da Fluent em GLIFOS (o nome está no
FluentSystemIcons-Regular.json do repositório deles) e gere de novo. O teste
GlifosDoLinuxCobremOsDoWindows avisa quando faltar algum.
"""
import json
import os
import sys
import urllib.request

from fontTools.fontBuilder import FontBuilder
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont

# a versão da Fluent UI System Icons de onde saem os desenhos (a mesma do GTerm)
VERSAO = "a3de63245b4fa49c30e20d9838593a105affe774"
BASE = f"https://raw.githubusercontent.com/microsoft/fluentui-system-icons/{VERSAO}/fonts/"

# código da Segoe (o nome dela no comentário) -> ícone da Fluent
GLIFOS = {
    0xE70D: "chevron_down_20_regular",          # ChevronDown
    0xE70E: "chevron_up_20_regular",            # ChevronUp
    0xE70F: "edit_20_regular",                  # Edit
    0xE710: "add_20_regular",                   # Add
    0xE711: "dismiss_20_regular",               # Cancel
    0xE713: "settings_20_regular",              # Settings
    0xE71A: "stop_20_regular",                  # Stop
    0xE721: "search_20_regular",                # Search
    0xE723: "attach_20_regular",                # Attach
    0xE72C: "arrow_clockwise_20_regular",       # Refresh
    0xE72D: "share_20_regular",                 # Share
    0xE72E: "lock_closed_20_regular",           # Lock
    0xE733: "prohibited_20_regular",            # Blocked
    0xE736: "book_open_20_regular",             # ReadingMode
    0xE738: "subtract_20_regular",              # Remove
    0xE73E: "checkmark_20_regular",             # CheckMark
    0xE74A: "arrow_up_20_regular",              # Up
    0xE74B: "arrow_down_20_regular",            # Down
    0xE74D: "delete_20_regular",                # Delete
    0xE74E: "save_20_regular",                  # Save
    0xE751: "arrow_enter_left_20_regular",      # ReturnKey
    0xE756: "window_console_20_regular",        # CommandPrompt
    0xE762: "multiselect_ltr_20_regular",       # MultiSelect
    0xE76C: "chevron_right_20_regular",         # ChevronRight
    0xE771: "paint_brush_20_regular",           # Personalize
    0xE774: "globe_20_regular",                 # Globe
    0xE777: "arrow_reset_20_regular",           # UpdateRestore
    0xE77B: "person_20_regular",                # Contact
    0xE783: "error_circle_20_regular",          # Error
    0xE786: "slide_play_20_regular",            # Slideshow
    0xE790: "color_20_regular",                 # Color
    0xE7A7: "arrow_undo_20_regular",            # Undo
    0xE7B8: "box_20_regular",                   # Package
    0xE7BA: "warning_20_regular",               # Warning
    0xE80F: "home_20_regular",                  # Home
    0xE81C: "history_20_regular",               # History
    0xE838: "folder_open_20_regular",           # FolderOpen
    0xE845: "arrow_hook_up_left_20_regular",    # RevToggleKey (o Reverter)
    0xE890: "eye_20_regular",                   # View
    0xE895: "arrow_sync_20_regular",            # Sync
    0xE896: "arrow_download_20_regular",        # Download
    0xE898: "arrow_upload_20_regular",          # Upload
    0xE8A5: "document_20_regular",              # Document
    0xE8A7: "open_20_regular",                  # OpenInNewWindow
    0xE8AB: "arrow_swap_20_regular",            # Switch
    0xE8B3: "select_all_on_20_regular",         # SelectAll
    0xE8B7: "folder_20_regular",                # Folder
    0xE8BD: "chat_20_regular",                  # Message
    0xE8C8: "copy_20_regular",                  # Copy
    0xE8CB: "arrow_sort_20_regular",            # Sort
    0xE8EC: "tag_20_regular",                   # Tag
    0xE8EE: "arrow_repeat_all_20_regular",      # RepeatAll
    0xE8F0: "directions_20_regular",            # Directions
    0xE8F1: "library_20_regular",               # Library
    0xE8F4: "folder_add_20_regular",            # NewFolder
    0xE90F: "wrench_20_regular",                # Repair
    0xE943: "braces_20_regular",                # Code
    0xE946: "info_20_regular",                  # Info
    0xEA3C: "merge_20_regular",                 # MergeCall (o Mesclar)
    0xEA3D: "arrow_routing_20_regular",         # PrivateCall (o cherry-pick)
    0xF003: "branch_20_regular",                # Relationship (a branch)
}

EM = 2048
FAMILIA = "GRepos Glifos"


def baixar(pasta, nome):
    caminho = os.path.join(pasta, nome)
    if not os.path.exists(caminho):
        urllib.request.urlretrieve(BASE + nome, caminho)
    return caminho


def main():
    raiz = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    cache = os.path.join(os.environ.get("XDG_CACHE_HOME", os.path.expanduser("~/.cache")), "grepos-glifos", VERSAO)
    os.makedirs(cache, exist_ok=True)

    fontes = {}
    for estilo in ("Regular", "Filled"):
        fonte = TTFont(baixar(cache, f"FluentSystemIcons-{estilo}.ttf"))
        with open(baixar(cache, f"FluentSystemIcons-{estilo}.json"), encoding="utf-8") as f:
            codigos = json.load(f)
        fontes[estilo.lower()] = (fonte, codigos, fonte.getBestCmap(), fonte.getGlyphSet())

    ordem = [".notdef"]
    desenhos = {".notdef": TTGlyphPen(None).glyph()}
    metricas = {".notdef": (EM, 0)}
    mapa = {}
    for codigo, nome in sorted(GLIFOS.items()):
        fonte, codigos, cmap, glifos = fontes["filled" if nome.endswith("_filled") else "regular"]
        origem = codigos.get("ic_fluent_" + nome)
        if origem is None or origem not in cmap:
            sys.exit(f"{nome} não existe na Fluent UI System Icons {VERSAO}")
        upm = fonte["head"].unitsPerEm
        # 20/16 a partir do centro, e do em da Fluent para o nosso
        k = EM / upm * 20 / 16
        meio = upm / 2
        caneta = TTGlyphPen(None)
        glifos[cmap[origem]].draw(TransformPen(caneta, (k, 0, 0, k, EM / 2 - meio * k, EM / 2 - meio * k)))
        glifo = f"uni{codigo:04X}"
        ordem.append(glifo)
        desenhos[glifo] = caneta.glyph()
        mapa[codigo] = glifo

    fb = FontBuilder(EM, isTTF=True)
    fb.setupGlyphOrder(ordem)
    fb.setupCharacterMap(mapa)
    fb.setupGlyf(desenhos)
    for glifo in ordem:
        g = desenhos[glifo]
        g.recalcBounds(fb.font["glyf"])
        metricas[glifo] = (EM, getattr(g, "xMin", 0))
    fb.setupHorizontalMetrics(metricas)
    fb.setupHorizontalHeader(ascent=EM, descent=0)
    fb.setupNameTable({
        "familyName": FAMILIA,
        "styleName": "Regular",
        "uniqueFontIdentifier": f"{FAMILIA} {VERSAO[:7]}",
        "fullName": FAMILIA,
        "psName": FAMILIA.replace(" ", ""),
        "version": "Version 1.000",
        "copyright": "Copyright (c) 2020 Microsoft Corporation",
        "licenseDescription": "MIT License. Desenhos da Fluent UI System Icons "
                              "(github.com/microsoft/fluentui-system-icons) nos códigos da Segoe Fluent Icons.",
        "licenseInfoURL": "https://github.com/microsoft/fluentui-system-icons/blob/main/LICENSE",
    })
    fb.setupOS2(version=4, sTypoAscender=EM, sTypoDescender=0, sTypoLineGap=0,
                usWinAscent=EM, usWinDescent=0, fsSelection=0x40 | 0x80)
    fb.setupPost()

    saida = os.path.join(raiz, "app", "Assets", "Fontes", "GReposGlifos.ttf")
    os.makedirs(os.path.dirname(saida), exist_ok=True)
    fb.save(saida)
    print(f"{saida}: {len(mapa)} glifos")


if __name__ == "__main__":
    main()
