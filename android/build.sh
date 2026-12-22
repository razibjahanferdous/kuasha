#!/usr/bin/env bash
# Builds Kuasha.apk without Gradle: only the Android SDK (build-tools + one platform) and a JDK are needed.
#   bash build.sh            build and sign android/Kuasha.apk
#   bash build.sh test       also compare the Java engine with the Windows engine's word lists (desktop JVM)
set -euo pipefail
cd "$(dirname "$0")"
VERSION_NAME=1.0.0
VERSION_CODE=1

SDK="${ANDROID_HOME:-${ANDROID_SDK_ROOT:-$LOCALAPPDATA/Android/Sdk}}"
SDK="${SDK//\\//}"
BT="$(ls -d "$SDK"/build-tools/*/ | sort -V | tail -1)"; BT="${BT%/}"
PLAT="$(ls -d "$SDK"/platforms/android-*/ | sort -V | tail -1)android.jar"
if [ -z "${JAVA_HOME:-}" ]; then for j in "/d/Program Files/Android/Android Studio/jbr" "/c/Program Files/Android/Android Studio/jbr"; do [ -x "$j/bin/javac" ] || [ -x "$j/bin/javac.exe" ] && JAVA_HOME="$j"; done; fi
JB="${JAVA_HOME:?Set JAVA_HOME to a JDK}/bin"
OUT=../build-android
rm -rf "$OUT/gen" "$OUT/cls" "$OUT/dex" "$OUT/assets"; mkdir -p "$OUT/gen" "$OUT/cls" "$OUT/dex" "$OUT/assets"

# the word lists are the same files the Windows app uses
cp ../words.txt ../english.txt ../words-big.txt ../pairs.txt "$OUT/assets/"

"$BT/aapt2" compile --dir res -o "$OUT/res.zip"
"$BT/aapt2" link -o "$OUT/base.apk" -I "$PLAT" --manifest AndroidManifest.xml -A "$OUT/assets" --java "$OUT/gen" \
    --min-sdk-version 23 --target-sdk-version 34 --version-code $VERSION_CODE --version-name $VERSION_NAME "$OUT/res.zip"
"$JB/javac" -encoding UTF-8 -Xlint:-options -source 11 -target 11 -classpath "$PLAT" -d "$OUT/cls" $(find src "$OUT/gen" -name '*.java')
"$JB/java" -cp "$BT/lib/d8.jar" com.android.tools.r8.D8 --release --min-api 23 --lib "$PLAT" --output "$OUT/dex" $(find "$OUT/cls" -name '*.class')
(cd "$OUT/dex" && "$BT/aapt" add ../base.apk classes.dex >/dev/null)
"$BT/zipalign" -f -p 4 "$OUT/base.apk" "$OUT/aligned.apk"

# the signing key stays on this computer (keystore/ is not in git); every update must be signed with the same key
KS=keystore/kuasha-release.jks
if [ ! -f "$KS" ]; then
    mkdir -p keystore
    head -c 24 /dev/urandom | base64 | tr -d '/+=\n' > keystore/pass.txt
    "$JB/keytool" -genkeypair -keystore "$KS" -storepass:file keystore/pass.txt -keypass:file keystore/pass.txt -alias kuasha \
        -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=Kuasha Keyboard" >/dev/null 2>&1
    echo "made a new signing key in android/keystore (keep a backup of that folder)"
fi
"$JB/java" -jar "$BT/lib/apksigner.jar" sign --ks "$KS" --ks-pass file:keystore/pass.txt --out Kuasha.apk "$OUT/aligned.apk"
rm -f Kuasha.apk.idsig
"$JB/java" -jar "$BT/lib/apksigner.jar" verify Kuasha.apk && echo "built android/Kuasha.apk ($(du -k Kuasha.apk | cut -f1) KB)"

if [ "${1:-}" = "test" ]; then
    "$JB/javac" -encoding UTF-8 -cp "$OUT/cls" -d "$OUT/test" test/Parity.java
    echo "engine test classes are in $OUT/test (see test/Parity.java)"
fi
