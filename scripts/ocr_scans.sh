#!/bin/bash
f="$1"; out="${f%.pdf}.ocr.txt"; [ -s "$out" ] && exit 0
tmp=$(mktemp -d); pdftoppm -r 300 -gray "$f" $tmp/p
: > "$out"
for img in $(ls $tmp/p*.pgm | sort -V); do
  tesseract "$img" - --psm 6 -l eng 2>/dev/null >> "$out"; printf '\f' >> "$out"
done
rm -rf $tmp
