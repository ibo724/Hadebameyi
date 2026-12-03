#!/bin/bash
# Mechanical health check of the repository after teammates' pushes.
#   ./Tools/Denetim.sh              -> whole repository
#   ./Tools/Denetim.sh <commit>     -> also summarises what changed since <commit>
# Exit code: 0 = no errors (warnings may exist), 1 = at least one error.
# Judgement calls (ownership, intent) are left to the /denetle command that runs this.

cd "$(dirname "$0")/.." || exit 2
BASE="${1:-}"
EXPECTED_UNITY="6000.3.11f1"
WARN_MB=20
ERROR_MB=50

errors=0
warnings=0
section() { echo; echo "== $1"; }
fail()    { echo "HATA: $*"; errors=$((errors + 1)); }
warn()    { echo "UYARI: $*"; warnings=$((warnings + 1)); }
ok()      { echo "tamam: $*"; }

TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT
git -c core.quotePath=false ls-files > "$TMP/all"

# ---------------------------------------------------------------- Unity version
section "Unity sürümü"
version=$(grep "m_EditorVersion:" ProjectSettings/ProjectVersion.txt | awk '{print $2}')
if [ "$version" = "$EXPECTED_UNITY" ]; then ok "$version"
else fail "ProjectVersion.txt $version diyor, beklenen $EXPECTED_UNITY. Biri projeyi başka sürümle açıp commit'lemiş."; fi

# ---------------------------------------------------------------- conflict markers
section "Çakışma işaretleri"
git -c core.quotePath=false grep -lE '^(<<<<<<<|>>>>>>>)( |$)' -- . ':!*.md' > "$TMP/conflicts"
if [ -s "$TMP/conflicts" ]; then
    while read -r f; do fail "çözülmemiş çakışma: $f"; done < "$TMP/conflicts"
else ok "yok"; fi

# ---------------------------------------------------------------- .meta pairs
section ".meta eşleşmeleri (Assets)"
grep '^Assets/' "$TMP/all" > "$TMP/assets"
grep '\.meta$' "$TMP/assets" | sed 's/\.meta$//' | sort -u > "$TMP/metas"
# Unity ignores dotfiles (.gitkeep) and files ending in ~, but their folders still get a .meta.
grep -v '\.meta$' "$TMP/assets" > "$TMP/nonmeta"
grep -vE '(^|/)\.[^/]*$|~$' "$TMP/nonmeta" > "$TMP/files"
awk -F/ '{ p=$1; for (i=2; i<NF; i++) { p=p"/"$i; print p } }' "$TMP/nonmeta" > "$TMP/dirs"
sort -u "$TMP/files" "$TMP/dirs" > "$TMP/expected"
comm -23 "$TMP/expected" "$TMP/metas" > "$TMP/missing_meta"
comm -13 "$TMP/expected" "$TMP/metas" > "$TMP/orphan_meta"
if [ -s "$TMP/missing_meta" ]; then
    while read -r f; do fail ".meta dosyası commit'lenmemiş: $f"; done < "$TMP/missing_meta"
fi
if [ -s "$TMP/orphan_meta" ]; then
    while read -r f; do warn "dosyası olmayan .meta: $f.meta"; done < "$TMP/orphan_meta"
fi
[ -s "$TMP/missing_meta" ] || [ -s "$TMP/orphan_meta" ] || ok "her dosyanın .meta'sı var"

# ---------------------------------------------------------------- duplicate GUIDs
section "Aynı GUID'i kullanan .meta dosyaları"
grep '\.meta$' "$TMP/all" | tr '\n' '\0' | xargs -0 grep -H -m1 '^guid:' 2>/dev/null \
    | sed -E 's/^(.*):guid: ([0-9a-f]+).*$/\2\t\1/' | sort > "$TMP/guids"
cut -f1 "$TMP/guids" | uniq -d > "$TMP/dup"
if [ -s "$TMP/dup" ]; then
    while read -r g; do fail "GUID $g birden çok dosyada: $(grep "^$g" "$TMP/guids" | cut -f2 | tr '\n' ' ')"; done < "$TMP/dup"
else ok "yok"; fi

# ---------------------------------------------------------------- dangling GUID references
section "Kayıp script ve prefab referansları (sahne / prefab)"
cut -f1 "$TMP/guids" > "$TMP/known"
if [ -d Library/PackageCache ]; then
    find -L Library/PackageCache -name '*.meta' -print0 | xargs -0 grep -h -m1 '^guid:' 2>/dev/null | awk '{print $2}' >> "$TMP/known"
    sort -u "$TMP/known" -o "$TMP/known"
    # Only m_Script and m_SourcePrefab: the references a teammate breaks by deleting or not committing a
    # script or prefab. Settings assets keep stale GUIDs from old package versions that Unity ignores.
    grep -E '^Assets/.*\.(unity|prefab)$' "$TMP/all" > "$TMP/yaml"
    tr '\n' '\0' < "$TMP/yaml" | xargs -0 grep -oE '(m_Script|m_SourcePrefab): \{fileID: -?[0-9]+, guid: [0-9a-f]{32}' 2>/dev/null \
        | sed -E 's/^(.*):(m_Script|m_SourcePrefab): .*guid: ([0-9a-f]{32})$/\1\t\3/' | sort -u > "$TMP/refs"
    # GUIDs starting with sixteen zeros are Unity built-in resources.
    awk -F'\t' 'NR==FNR { known[$1]=1; next } $2 !~ /^0000000000000000/ && !($2 in known) { print $1 "\t" $2 }' \
        "$TMP/known" "$TMP/refs" > "$TMP/dangling"
    if [ -s "$TMP/dangling" ]; then
        cut -f1 "$TMP/dangling" | sort | uniq -c | while read -r n f; do
            warn "$f içinde $n kayıp referans (Unity'de 'Missing' görünür)"
        done
    else ok "yok"; fi
else
    warn "Library/PackageCache yok; proje hiç açılmamış. Bu kontrol atlandı."
fi

# ---------------------------------------------------------------- LFS
section "Git LFS"
git -c core.quotePath=false check-attr --stdin filter < "$TMP/all" | grep ': filter: lfs$' | sed 's/: filter: lfs$//' | sort > "$TMP/should_lfs"
git -c core.quotePath=false lfs ls-files -n | sort > "$TMP/is_lfs"
comm -23 "$TMP/should_lfs" "$TMP/is_lfs" > "$TMP/not_lfs"
if [ -s "$TMP/not_lfs" ]; then
    while read -r f; do fail "LFS'e girmesi gereken dosya normal git'e girmiş: $f  (düzeltme: git add --renormalize)"; done < "$TMP/not_lfs"
else ok "LFS kurallarına uyulmuş"; fi
not_pulled=0
while IFS= read -r f; do
    if [ -f "$f" ] && head -c 40 "$f" | grep -q '^version https://git-lfs'; then
        warn "LFS dosyası indirilmemiş, yerine işaretçi duruyor: $f  (düzeltme: git lfs pull)"
        not_pulled=$((not_pulled + 1))
    fi
done < "$TMP/is_lfs"
[ "$not_pulled" -eq 0 ] && ok "bütün LFS dosyaları indirilmiş"

# ---------------------------------------------------------------- large files
section "Büyük dosyalar (LFS dışı)"
git -c core.quotePath=false ls-tree -r -l HEAD | awk -v w=$((WARN_MB * 1048576)) '$4 != "-" && $4 >= w { size=$4; sub(/^[^\t]*\t/, ""); print size "\t" $0 }' > "$TMP/big"
found_big=0
while IFS=$'\t' read -r size f; do
    grep -qxF "$f" "$TMP/is_lfs" && continue
    mb=$((size / 1048576))
    found_big=1
    if [ "$mb" -ge "$ERROR_MB" ]; then fail "$f ${mb} MB: GitHub 100 MB'ta reddeder, LFS'e alınmalı"
    else warn "$f ${mb} MB: büyük, depoyu şişirir"; fi
done < "$TMP/big"
[ "$found_big" -eq 0 ] && ok "${WARN_MB} MB üstü dosya yok"

# ---------------------------------------------------------------- build settings
section "Build Settings sahneleri"
missing_scene=0
grep -E '^\s*path: ' ProjectSettings/EditorBuildSettings.asset | sed -E 's/^\s*path: //' | while IFS= read -r s; do
    grep -qxF "$s" "$TMP/all" || echo "$s"
done > "$TMP/missing_scenes"
if [ -s "$TMP/missing_scenes" ]; then
    while read -r s; do fail "Build Settings'teki sahne depoda yok: $s"; done < "$TMP/missing_scenes"
else ok "listedeki sahnelerin hepsi var"; fi

# ---------------------------------------------------------------- files that must not be in git
section "Git'e girmemesi gereken dosyalar"
grep -E '^(Library|Temp|Logs|UserSettings|obj|Builds|\.vs)/|\.(csproj|sln|slnx|tmp|pidb|userprefs)$' "$TMP/all" > "$TMP/junk"
if [ -s "$TMP/junk" ]; then
    fail "$(wc -l < "$TMP/junk") istenmeyen dosya commit'lenmiş, ilki: $(head -1 "$TMP/junk")  (düzeltme: git rm --cached)"
else ok "yok"; fi

# ---------------------------------------------------------------- naming in _Game
section "Adlandırma (Assets/_Game)"
LC_ALL=C grep '^Assets/_Game/' "$TMP/all" | LC_ALL=C grep -E '[^ -~]| ' > "$TMP/badnames"
if [ -s "$TMP/badnames" ]; then
    while read -r f; do warn "Türkçe karakter ya da boşluk: $f"; done < "$TMP/badnames"
else ok "uygun"; fi

# ---------------------------------------------------------------- changes since BASE
if [ -n "$BASE" ]; then
    section "$BASE sonrası değişiklikler"
    git log --no-merges --format='%h  %an  %s' "$BASE..HEAD"
    echo
    echo "-- Yazar bazında değişen dosya sayısı"
    git log --no-merges --format='@%an' --name-only "$BASE..HEAD" \
        | awk '/^@/ { a=substr($0,2); next } NF { n[a]++ } END { for (k in n) print "  " k ": " n[k] }'
    echo
    echo "-- _Game dışında değişen dosyalar (takım lideri bakmalı)"
    git -c core.quotePath=false diff --name-only "$BASE..HEAD" \
        | grep -vE '^Assets/_Game/|^Documents/Jam/' | sed 's/^/  /'
    echo
    echo "-- main'e Pull Request olmadan girmiş olabilecek commit'ler"
    git log --first-parent --no-merges --format='  %h  %an  %s' "$BASE..HEAD" | grep -v '(#[0-9]*)' || echo "  yok"
fi

echo
echo "Sonuç: $errors hata, $warnings uyarı"
[ "$errors" -eq 0 ]
