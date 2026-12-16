#!/usr/bin/env bash
# ============================================================
# build.sh
# ------------------------------------------------------------
# Builds libdvdnav_plugin.dll, the VLC plugin Transcode Tools plays
# DVDs with. VideoLAN's LibVLC package leaves it out (it is GPL), and
# the one in a VLC install has libdvdcss built in. This one is made
# from VLC's own source without libdvdcss: the backups it plays are
# already decrypted.
#
# Run on Ubuntu (WSL will do):
#   sudo apt install gcc-mingw-w64-x86-64 autoconf automake libtool \
#                    pkg-config make git curl unzip
#   ./build.sh
#
# Writes to out/:
#   libdvdnav_plugin.dll      goes in TranscodeTools/Ripping/Player/vlc_plugins
#   dvd_plugin_source.tar.gz  the source it was built from; the GPL wants
#                             it offered wherever the plugin is, so it is
#                             attached to each release
#
# The versions are VLC 3.0.24's own. VLC_VERSION must match the
# VideoLAN.LibVLC.Windows package in TranscodeTools.csproj.
# ============================================================
set -euo pipefail

VLC_VERSION=3.0.24
DVDREAD_VERSION=6.1.3
DVDNAV_VERSION=6.1.1

HOST=x86_64-w64-mingw32
HERE=$(cd "$(dirname "$0")" && pwd)
OUT=$HERE/out
WORK=$(mktemp -d)
trap 'rm -rf "$WORK"' EXIT
PREFIX=$WORK/prefix
SOURCE=$WORK/dvd_plugin_source

mkdir -p "$OUT" "$SOURCE"
cp "$0" "$HERE/plugin_config.h" "$SOURCE/"
cd "$SOURCE"

echo "Getting the source"
export GIT_CONFIG_COUNT=1 GIT_CONFIG_KEY_0=advice.detachedHead GIT_CONFIG_VALUE_0=false
git clone -q --depth 1 -b "$DVDREAD_VERSION" https://code.videolan.org/videolan/libdvdread
git clone -q --depth 1 -b "$DVDNAV_VERSION" https://code.videolan.org/videolan/libdvdnav
git clone -q --depth 1 -b "$VLC_VERSION" --filter=blob:none --sparse https://github.com/videolan/vlc
git -C vlc sparse-checkout set include src/text modules/access modules/demux/mpeg \
    contrib/src/dvdread contrib/src/dvdnav
curl -fsSL -o "$WORK/libvlc.zip" \
    "https://api.nuget.org/v3-flatcontainer/videolan.libvlc.windows/$VLC_VERSION/videolan.libvlc.windows.$VLC_VERSION.nupkg"
unzip -q "$WORK/libvlc.zip" 'build/x64/include/*' build/x64/libvlccore.lib -d "$WORK/libvlc"
SDK=$WORK/libvlc/build/x64

# VLC's fixes, in the order its rules.mak applies them.
fix() {
    local library=$1 name
    while read -r name; do
        echo "Applying $library/$name"
        patch -s -d "lib$library" -p1 < "vlc/contrib/src/$library/$name"
    done < <(grep -oP '(?<=\$\(SRC\)/'"$library"'/)\S+\.patch' "vlc/contrib/src/$library/rules.mak")
}
fix dvdread
fix dvdnav
rm -rf ./*/.git
tar czf "$OUT/dvd_plugin_source.tar.gz" -C "$WORK" dvd_plugin_source

build_library() {
    echo "Building $1"
    (
        cd "$1"
        autoreconf -fi ${2:-}
        PKG_CONFIG_LIBDIR=$PREFIX/lib/pkgconfig ./configure --host=$HOST --prefix="$PREFIX" \
            --disable-shared --enable-static CFLAGS=-O2 ${3:-}
        make -j"$(nproc)" install
    ) > "$WORK/$1.log" 2>&1 || { tail -30 "$WORK/$1.log"; exit 1; }
}
build_library libdvdread "" --without-libdvdcss
build_library libdvdnav "-I m4"

echo "Building the plugin"
$HOST-gcc -shared -s -O2 -std=gnu11 -static-libgcc -o "$OUT/libdvdnav_plugin.dll" \
    -include "$HERE/plugin_config.h" \
    -D__PLUGIN__ -DMODULE_NAME=dvdnav -DMODULE_STRING='"dvdnav"' \
    -DVLC_MODULE_LICENSE=VLC_LICENSE_GPL_2_PLUS \
    -D_FILE_OFFSET_BITS=64 -D_WIN32_WINNT=0x0601 -Wno-attribute-warning \
    -I"$SDK/include/vlc/plugins" -Ivlc/include -Ivlc/modules -Ivlc/modules/access -I"$PREFIX/include" \
    vlc/modules/access/dvdnav.c \
    -L"$PREFIX/lib" -ldvdnav -ldvdread "$SDK/libvlccore.lib" -lws2_32

ls -l "$OUT"
