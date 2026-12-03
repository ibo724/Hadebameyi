# Ekipteki herkes depoyu klonladıktan sonra BIR KEZ calistirir:
#   powershell -ExecutionPolicy Bypass -File .\Tools\Setup-Git.ps1
#
# Yaptiklari (yalnizca bu depo icin, global ayarlara dokunmaz):
#   1. Git LFS'i etkinlestirir ve LFS dosyalarini (ses, gorsel, model) indirir.
#   2. Unity'nin sahne/prefab akilli birlestiricisini (UnityYAMLMerge) tanitir.
#      .gitattributes zaten *.unity, *.prefab, *.asset ... icin "merge=unityyamlmerge" diyor;
#      bu surucu tanimlanmazsa git o dosyalarda duz metin birlestirmesi yapar ve sahne bozulabilir.

param(
    # Unity farkli bir yere kuruluysa: -UnityEditor "D:\Unity\6000.3.11f1\Editor"
    [string]$UnityEditor = ""
)

$ErrorActionPreference = "Stop"
$repo = Split-Path -Parent $PSScriptRoot
Set-Location $repo

$version = ((Get-Content "ProjectSettings\ProjectVersion.txt" | Select-String "m_EditorVersion:") -split ":\s*")[1].Trim()
Write-Host "Proje Unity surumu: $version"

# 1. Git LFS
git lfs version | Out-Null
if (-not $?) { throw "Git LFS bulunamadi. Git for Windows'u guncelle ya da https://git-lfs.com adresinden kur." }
git lfs install --local | Out-Null
git lfs pull
Write-Host "[OK] Git LFS etkin, dosyalar indirildi."

# 2. UnityYAMLMerge
if ($UnityEditor -eq "") { $UnityEditor = "C:\Program Files\Unity\Hub\Editor\$version\Editor" }
$merge = Join-Path $UnityEditor "Data\Tools\UnityYAMLMerge.exe"
if (-not (Test-Path $merge)) {
    Write-Warning "UnityYAMLMerge bulunamadi: $merge"
    Write-Warning "Unity $version'i Unity Hub'dan kur, ya da yolu ver: -UnityEditor 'D:\...\Editor'"
    exit 1
}
$mergeForGit = $merge -replace '\\', '/'
git config --local merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
git config --local merge.unityyamlmerge.driver "'$mergeForGit' merge -h -p --force %O %B %A %A"
git config --local merge.unityyamlmerge.recursive binary
Write-Host "[OK] UnityYAMLMerge tanitildi: $merge"

# 3. Kucuk kolayliklar
git config --local pull.rebase false      # pull = merge; yeni baslayanlar icin en az surprizli
git config --local fetch.prune true       # silinen uzak dallar listeden kalksin

Write-Host ""
Write-Host "Kurulum tamam. Simdi Unity Hub'dan projeyi Unity $version ile ac."
