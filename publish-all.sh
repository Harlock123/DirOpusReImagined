#!/bin/bash
# Publish single-file, self-contained builds of DirOpusReImagined for every supported platform.
#
# Each platform gets its own folder under publish/<rid>/ containing:
#   - a single-file executable (managed + native libraries bundled inside it)
#   - Configuration.xml         (kept SEPARATE from the exe, platform-appropriate, user-editable)
#   - Assets/                   (icons the app loads from disk at runtime)
#   - DORI-User-Guide.pdf       (the user guide, from docs/manual)
# A release .zip per platform is also written to dist/.
#
# macOS gets DirOpusReImagined.app instead: the program in Contents/MacOS, the icon and Info.plist from
# packaging/macos, and the config, BOOKMARKS.MD and Assets in Contents/Resources (the first start copies the
# config and bookmarks to ~/Library/Application Support/dori/; see AppBundle.cs). On a Mac the bundle is
# signed ad hoc, which Apple silicon needs before it will run anything; anywhere else it is left unsigned, so
# release builds for macOS are made on a Mac (CI uses a macos-15 runner for them).
#
# Usage:
#   ./publish-all.sh                 # build all platforms
#   ./publish-all.sh osx-arm64       # build only the listed RID(s)
#   ./publish-all.sh win-x64 win-x86
#
# Cross-publishing works from any OS (the SDK pulls the target runtime pack), so this can build
# the Windows and Linux outputs from macOS, etc.

set -e

PROJECT="DirOpusReImagined.csproj"
CONFIG="Release"
OUT_BASE="publish"
DIST_BASE="dist"
APP_NAME="DirOpusReImagined"

command -v dotnet >/dev/null 2>&1 || { echo "ERROR: 'dotnet' not found on PATH" >&2; exit 1; }

VERSION=$(grep -oE '<AssemblyVersion>[^<]+' "${PROJECT}" | head -1 | sed 's/<AssemblyVersion>//')
if [ -z "${VERSION}" ]; then
    echo "ERROR: Could not determine version from ${PROJECT}" >&2
    exit 1
fi

# RID : human-readable label
TARGETS=(
    "win-x64:Windows Intel/AMD 64-bit"
    "win-x86:Windows Intel/AMD 32-bit"
    "win-arm64:Windows ARM"
    "osx-x64:macOS Intel"
    "osx-arm64:macOS Apple Silicon"
    "linux-x64:Linux Intel/AMD 64-bit"
    "linux-arm64:Linux ARM"
)

# Which source config file ships (renamed to Configuration.xml) for a given RID.
config_for() {
    case "$1" in
        win-*)   echo "Configuration.xml" ;;
        osx-*)   echo "MACConfiguration .xml" ;;
        linux-*) echo "LINUXConfiguration.xml" ;;
        *)       echo "Configuration.xml" ;;
    esac
}

# Optional subset of RIDs from the command line (empty = build everything).
SELECT="$*"

# Puts a macOS target's published files in DirOpusReImagined.app, and signs it where codesign exists.
make_app_bundle() {
    local outdir="$1" app="$1/${APP_NAME}.app"
    # CFBundleVersion is numbers and dots only: 0.3.0.0 goes in as 0.3.0.
    local bundle_version
    bundle_version="$(echo "${VERSION}" | cut -d. -f1-3)"

    rm -rf "${app}"
    mkdir -p "${app}/Contents/MacOS" "${app}/Contents/Resources"
    mv "${outdir}/${APP_NAME}" "${app}/Contents/MacOS/${APP_NAME}"
    chmod +x "${app}/Contents/MacOS/${APP_NAME}"
    for item in Configuration.xml BOOKMARKS.MD Assets; do
        [ -e "${outdir}/${item}" ] && mv "${outdir}/${item}" "${app}/Contents/Resources/"
    done
    cp Assets/AppIcon.icns "${app}/Contents/Resources/AppIcon.icns"
    sed "s/__VERSION__/${bundle_version}/g" packaging/macos/Info.plist > "${app}/Contents/Info.plist"

    if command -v codesign >/dev/null 2>&1; then
        # Ad hoc (there's no developer ID): seals Info.plist, the icon and the resources into the signature.
        codesign --force --sign - "${app}"
        codesign --verify --deep --strict --verbose=2 "${app}"
    else
        echo "   NOTE: codesign not found; ${APP_NAME}.app is unsigned (Apple silicon won't run it until it is signed)" >&2
    fi
}

build_one() {
    rid="$1"
    label="$2"
    outdir="${OUT_BASE}/${rid}"
    zip_path="${DIST_BASE}/${APP_NAME}-${VERSION}-${rid}.zip"

    echo "==> ${label} (${rid})"

    rm -rf "${outdir}"

    dotnet publish "${PROJECT}" \
        -c "${CONFIG}" \
        -r "${rid}" \
        --self-contained true \
        -p:PublishSingleFile=true \
        -p:IncludeNativeLibrariesForSelfExtract=true \
        -p:EnableCompressionInSingleFile=true \
        -p:DebugType=none \
        -p:DebugSymbols=false \
        -o "${outdir}"

    # Ship the platform-appropriate config as a SEPARATE, editable file beside the exe.
    src_cfg="$(config_for "${rid}")"
    if [ -f "${src_cfg}" ]; then
        cp "${src_cfg}" "${outdir}/Configuration.xml"
    else
        echo "   WARNING: config '${src_cfg}' not found; using whatever the build emitted" >&2
    fi

    # The user guide travels with the program.
    if [ -f "docs/manual/DORI-User-Guide.pdf" ]; then
        cp "docs/manual/DORI-User-Guide.pdf" "${outdir}/"
    else
        echo "   WARNING: docs/manual/DORI-User-Guide.pdf not found; the zip has no user guide" >&2
    fi

    # Tidy up stray artifacts so the folder is just exe + config + Assets + the guide.
    rm -f "${outdir}"/*.pdb "${outdir}/.DS_Store"
    rm -rf "${outdir}/bin"

    case "${rid}" in osx-*) make_app_bundle "${outdir}" ;; esac

    # Zip the platform folder for release distribution.
    mkdir -p "${DIST_BASE}"
    rm -f "${zip_path}"
    # -y keeps any links as links; COPYFILE_DISABLE keeps macOS from adding ._ files.
    ( cd "${OUT_BASE}" && COPYFILE_DISABLE=1 zip -rqy "../${zip_path}" "${rid}" )
    echo "   -> ${outdir}/   (zip: ${zip_path}, $(du -h "${zip_path}" | cut -f1))"
    echo ""
}

echo "============================================"
echo " DirOpusReImagined v${VERSION} - Multi-Platform Publish"
echo "============================================"
echo ""

for entry in "${TARGETS[@]}"; do
    rid="${entry%%:*}"
    label="${entry##*:}"

    # If a subset was requested, skip anything not in it.
    if [ -n "${SELECT}" ]; then
        case " ${SELECT} " in
            *" ${rid} "*) ;;   # selected
            *) continue ;;      # not selected
        esac
    fi

    build_one "${rid}" "${label}"
done

echo "============================================"
echo " All builds complete."
echo "   Binaries:     ${OUT_BASE}/<rid>/"
echo "   Release zips: ${DIST_BASE}/"
echo "============================================"
echo ""
ls -lh "${DIST_BASE}"/*.zip 2>/dev/null || true
