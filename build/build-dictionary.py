import csv
import re
import sys
from collections import defaultdict
from zipfile import ZIP_DEFLATED, ZipFile

# Keep only the fields needed for lookup. Each two-letter prefix decompresses independently.
sections = defaultdict(bytearray)
with open(sys.argv[1], encoding="utf-8-sig", newline="") as source:
    for row in csv.DictReader(source):
        word = row["word"].lower()
        if not re.fullmatch(r"[a-z]+(?:['-][a-z]+)*", word):
            continue
        meanings = " ".join(row["translation"].replace(r"\r", "").split())
        if not meanings:
            continue
        phonetic = " ".join(row["phonetic"].split()).replace("ә", "ə")
        sections[word[:2]].extend(f"{word}\t{phonetic}\t{meanings}\n".encode())

with ZipFile(sys.argv[2], "w", ZIP_DEFLATED) as dictionary:
    for prefix, entries in sections.items():
        dictionary.writestr(prefix, entries)
