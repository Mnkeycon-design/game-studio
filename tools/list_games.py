#!/usr/bin/env python3
"""Prints the game portfolio as a Markdown table, built from each game's own games/<folder>/game.json.

New games never edit a shared file: they add their own folder with a game.json, and this script
lists them. Run from the repository root:  python3 tools/list_games.py
"""
import json
import pathlib

root = pathlib.Path(__file__).resolve().parent.parent / "games"
rows = []
for meta in sorted(root.glob("*/game.json")):
    g = json.loads(meta.read_text(encoding="utf-8"))
    folder = meta.parent.name
    rows.append(f"| {g['date']} | {g['name']} | {g['pitch']} | [games/{folder}](games/{folder}) |")
print("| Date | Game | Pitch | Folder |")
print("|---|---|---|---|")
print("\n".join(rows))
