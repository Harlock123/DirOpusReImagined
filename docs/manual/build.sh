#!/usr/bin/env bash
# Builds the user guide, DORI-User-Guide.docx and its PDF, from build.js and the pictures in ScreenShots/.
#   docs/manual/build.sh
# Needs Node (npm install here installs docx) and LibreOffice. The pictures are screenshots of the running
# app (Ctrl+Shift+P saves one of any window); replace them in ScreenShots/ and run this again.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
repo="$(cd "$here/../.." && pwd)"
version="$(sed -n 's:.*<AssemblyVersion>\([0-9]*\.[0-9]*\.[0-9]*\).*</AssemblyVersion>.*:\1:p' "$repo/DirOpusReImagined.csproj")"
out="$here/DORI-User-Guide"

[[ -d "$here/node_modules/docx" ]] || (cd "$here" && npm install --silent)
(cd "$here" && node build.js "$version" "$out.docx")
zip -d "$out.docx" '*/' >/dev/null 2>&1 || true
soffice --headless --convert-to pdf --outdir "$here" "$out.docx" >/dev/null
echo "Wrote $out.docx and $out.pdf (version $version)."
