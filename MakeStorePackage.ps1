# Builds the Microsoft Store package of Convert to Markdown.
#   -Test : makes a signed TEST copy, "Convert to Markdown (Test)", that installs next to the Store app
#           (its own identity and menu entry; signed with a certificate of this PC, made and trusted the first time).
#           Result: StoreBuild\ConvertToMarkdown_test.msix
#   (no -Test) : makes the package to upload to Partner Center, with the identity from StoreIdentity.txt.
#                Asks for the version number, and after a good build saves it in StoreIdentity.txt and the project.
#                It is not signed: Microsoft signs it when the Store accepts it. Result: Output\
#   -Version 2.1.0.0 : use this version without asking.
param([switch]$Test, [string]$Version)
$ErrorActionPreference = 'Stop'
$here  = Split-Path -Parent $MyInvocation.MyCommand.Path
$work  = Join-Path $here 'StoreBuild'
$stage = Join-Path $work 'stage'
$out   = Join-Path $here 'Output'

# ---- 1. identity ----
$id = @{}
Get-Content (Join-Path $here 'StoreIdentity.txt') | Where-Object { $_ -match '^\s*([A-Za-z]+)\s*=\s*(.+?)\s*$' } |
    ForEach-Object { if ($_ -match '^\s*([A-Za-z]+)\s*=\s*(.+?)\s*$') { $id[$Matches[1]] = $Matches[2] } }
if ($Test) {
    $id.Name = 'ConvertToMarkdown.Test'; $id.Publisher = 'CN=ConvertToMarkdown'; $id.PublisherName = 'Convert to Markdown (test)'
}
foreach ($k in 'Name', 'Publisher', 'PublisherName', 'Version') {
    if (-not $id[$k] -or $id[$k] -like 'PASTE*') {
        Write-Host "StoreIdentity.txt: '$k' is not filled in yet. Copy it from Partner Center > Product identity." -ForegroundColor Red
        exit 1
    }
}
$pattern = '^\d{1,4}\.\d{1,4}\.\d{1,4}\.0$'
if ($id.Version -notmatch $pattern) { Write-Host 'StoreIdentity.txt: Version must look like 2.0.0.0 (last number 0).' -ForegroundColor Red; exit 1 }
$last = [version]$id.Version
if ($Test) {
    # a new number each time, so Windows always replaces the older test copy
    $now = Get-Date
    $id.Version = '{0}.{1}.{2}.0' -f $last.Major, [int]($now.Date - [datetime]'2026-01-01').TotalDays, [int][math]::Floor($now.TimeOfDay.TotalMinutes)
}
else {
    $next = '{0}.{1}.0.0' -f $last.Major, ($last.Minor + 1)
    if (-not $Version) {
        Write-Host ''
        Write-Host "Last version built: $last"
        Write-Host "Press Enter to build version $next, or type another number (last number 0) and press Enter."
        $Version = (Read-Host 'Version').Trim()
        if (-not $Version) { $Version = $next }
    }
    if ($Version -notmatch $pattern) { Write-Host 'Version must look like 2.1.0.0 (last number 0).' -ForegroundColor Red; exit 1 }
    if ([version]$Version -lt $last) { Write-Host "Version $Version is older than $last. The Store only takes newer ones." -ForegroundColor Red; exit 1 }
    $id.Version = $Version
}
Write-Host ("Package: {0}  {1}  version {2}" -f $id.Name, $id.Publisher, $id.Version)

# ---- 2. tools (makeappx / signtool / makepri from the Microsoft.Windows.SDK.BuildTools package, or the Windows SDK) ----
& dotnet restore (Join-Path $here 'ConvertToMarkdown.csproj') -r win-x64 | Out-Null          # downloads the tools the first time
if ($LASTEXITCODE -ne 0) { throw 'dotnet restore failed' }
$nugetRoot = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $env:USERPROFILE '.nuget\packages' }
$places = @((Join-Path $nugetRoot 'microsoft.windows.sdk.buildtools'), (Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin')) | Where-Object { Test-Path $_ }
function Find-Tool($name) {
    foreach ($p in $places) {
        $t = Get-ChildItem -Path $p -Recurse -Filter $name -ErrorAction SilentlyContinue |
             Where-Object { $_.FullName -match '\\x64\\' } | Sort-Object FullName -Descending | Select-Object -First 1
        if ($t) { return $t.FullName }
    }
    return $null
}
$makeappx = Find-Tool 'makeappx.exe'
$signtool = Find-Tool 'signtool.exe'
if (-not $makeappx) { Write-Host 'makeappx.exe was not found among the downloaded packaging tools.' -ForegroundColor Red; exit 1 }

# ---- 3. the app (one self-contained file) ----
Write-Host 'Building the app...'
if (Test-Path $work) { Remove-Item $work -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage | Out-Null
$asmVersion = $id.Version -replace '\.0$', ''
& dotnet publish (Join-Path $here 'ConvertToMarkdown.csproj') -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
    "-p:Version=$asmVersion" -o (Join-Path $work 'app')
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }
Copy-Item (Join-Path $work 'app\ConvertToMarkdown.exe') $stage
Copy-Item (Join-Path $here 'THIRD-PARTY NOTICES.txt') $stage

# ---- 4. the AI engine (llama.cpp, Vulkan build), inside the package; downloaded once and kept in engine-cache ----
$cache = Join-Path $here 'engine-cache'
New-Item -ItemType Directory -Force -Path $cache | Out-Null
$zip = Get-ChildItem $cache -Filter '*.zip' -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $zip) {
    Write-Host 'Downloading the AI engine (once)...'
    $rels = Invoke-RestMethod -Uri 'https://api.github.com/repos/ggml-org/llama.cpp/releases?per_page=15' -Headers @{ 'User-Agent' = 'ConvertToMarkdown-build' }
    $asset = $null
    foreach ($r in $rels) {
        if ($r.draft) { continue }
        $asset = $r.assets | Where-Object { $_.name -match 'win-vulkan-x64' -and $_.name -like '*.zip' } | Select-Object -First 1
        if ($asset) { break }
    }
    if (-not $asset) { throw 'The AI engine download was not found. Try again later.' }
    $zipPath = Join-Path $cache $asset.name
    Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zipPath
    $zip = Get-Item $zipPath
}
Write-Host ('AI engine: ' + $zip.Name)
$engTmp = Join-Path $work 'engine'
Expand-Archive -Path $zip.FullName -DestinationPath $engTmp -Force
$server = Get-ChildItem $engTmp -Recurse -Filter 'llama-server.exe' | Select-Object -First 1
if (-not $server) { throw 'The AI engine download did not contain llama-server.exe' }
New-Item -ItemType Directory -Force -Path (Join-Path $stage 'engine') | Out-Null
Copy-Item (Join-Path $server.DirectoryName '*') (Join-Path $stage 'engine') -Recurse

# ---- 5. manifest and pictures ----
New-Item -ItemType Directory -Force -Path (Join-Path $stage 'Assets') | Out-Null
Copy-Item (Join-Path $here 'Package\Assets\*') (Join-Path $stage 'Assets')
$m = Get-Content (Join-Path $here 'Store\AppxManifest.xml') -Raw
$esc = { param($v) [System.Security.SecurityElement]::Escape($v) }
$m = $m.Replace('$NAME$', (& $esc $id.Name)).Replace('$PUBLISHER$', (& $esc $id.Publisher)).Replace('$PUBLISHERNAME$', (& $esc $id.PublisherName)).Replace('$VERSION$', $id.Version)
if ($Test) {
    # its own name and menu entry, so it can be installed next to the Store app (the menu id is also in MenuCommand.cs)
    $m = $m.Replace('6E4B2D1C-8F3A-4C7B-9A21-5D0E7F3B8C42', 'B7D9A3F2-1C64-4E8B-A5D0-93F2C6E81B57')
    $m = $m.Replace('<DisplayName>Convert to Markdown</DisplayName>', '<DisplayName>Convert to Markdown (Test)</DisplayName>')
    $m = $m.Replace('<uap:DisplayName>Convert to Markdown</uap:DisplayName>', '<uap:DisplayName>Convert to Markdown (Test)</uap:DisplayName>')
    $m = $m.Replace('DisplayName="Convert to Markdown"', 'DisplayName="Convert to Markdown (Test)"')
    $m = $m.Replace('DisplayName="Convert to Markdown menu"', 'DisplayName="Convert to Markdown (Test) menu"')
    $m = $m.Replace('Name="converttomarkdown"', 'Name="converttomarkdowntest"')
}
[System.IO.File]::WriteAllText((Join-Path $stage 'AppxManifest.xml'), $m, (New-Object System.Text.UTF8Encoding($false)))

# ---- 5b. picture index (resources.pri) ----
# Without it Windows cannot pick the right picture size, and draws the small logo on a coloured square
# (your accent colour) in the taskbar and Start menu.
$makepri = Find-Tool 'makepri.exe'
if (-not $makepri) { throw 'makepri.exe was not found among the downloaded packaging tools.' }
foreach ($base in 'Square44x44Logo.png', 'Square150x150Logo.png', 'StoreLogo.png') {
    $f = Join-Path $stage "Assets\$base"
    if (Test-Path $f) { Remove-Item $f -Force }      # the .scale-NNN versions replace it
}
$priConfig = Join-Path $work 'priconfig.xml'
& $makepri createconfig /cf $priConfig /dq en-US /pv 10.0.0 /o | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'makepri createconfig failed' }
& $makepri new /pr $stage /cf $priConfig /mn (Join-Path $stage 'AppxManifest.xml') /of (Join-Path $stage 'resources.pri') /o | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'makepri failed' }

# ---- 6. pack ----
New-Item -ItemType Directory -Force -Path $out | Out-Null
# the test package is temporary (rebuilt every time); the upload file goes to Output\
$msix = if ($Test) { Join-Path $work 'ConvertToMarkdown_test.msix' }
        else { Join-Path $out ("ConvertToMarkdown_{0}_x64.msix" -f $id.Version) }
if (Test-Path $msix) { Remove-Item $msix -Force }
& $makeappx pack /d $stage /p $msix /o
if ($LASTEXITCODE -ne 0) { throw 'makeappx failed' }

if ($Test) {
    if (-not $signtool) { throw 'signtool.exe was not found among the downloaded packaging tools.' }
    # the signing certificate of this PC: made once, kept in %LOCALAPPDATA%\ConvertToMarkdown\signing
    $sign = Join-Path $env:LOCALAPPDATA 'ConvertToMarkdown\signing'
    $pfx  = Join-Path $sign 'ConvertToMarkdown.pfx'
    $cer  = Join-Path $sign 'ConvertToMarkdown.cer'
    $pass = 'convert-to-markdown-local'
    if (-not (Test-Path $pfx)) {
        Write-Host 'Making the test signing certificate (once)...'
        New-Item -ItemType Directory -Force -Path $sign | Out-Null
        $c = New-SelfSignedCertificate -Type Custom -Subject 'CN=ConvertToMarkdown' -KeyUsage DigitalSignature `
             -FriendlyName 'Convert to Markdown package' -CertStoreLocation 'Cert:\CurrentUser\My' `
             -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}') -NotAfter (Get-Date).AddYears(10)
        Export-PfxCertificate -Cert $c -FilePath $pfx -Password (ConvertTo-SecureString -String $pass -Force -AsPlainText) | Out-Null
        Export-Certificate -Cert $c -FilePath $cer | Out-Null
    }
    # Windows only installs the test package when it trusts that certificate: asks for administrator permission once
    $thumb = (New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($cer)).Thumbprint
    if (-not (Test-Path "Cert:\LocalMachine\TrustedPeople\$thumb")) {
        Write-Host 'Windows will ask for permission once, to trust the test certificate of this PC.'
        Start-Process powershell -Verb RunAs -Wait -ArgumentList '-NoProfile', '-Command', "Import-Certificate -FilePath '$cer' -CertStoreLocation Cert:\LocalMachine\TrustedPeople"
        if (-not (Test-Path "Cert:\LocalMachine\TrustedPeople\$thumb")) { throw 'The test certificate was not trusted, so the test package cannot be installed.' }
    }
    & $signtool sign /fd SHA256 /f $pfx /p $pass $msix | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'signtool failed' }
}
else {
    # a good build: remember the version (StoreIdentity.txt and the project), keeping the rest of each file as it is
    function Set-Text($path, $find, $replace) {
        $bytes = [System.IO.File]::ReadAllBytes($path)
        $bom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
        $text = [System.IO.File]::ReadAllText($path)
        $new = [regex]::Replace($text, $find, $replace)
        if ($new -ne $text) { [System.IO.File]::WriteAllText($path, $new, (New-Object System.Text.UTF8Encoding($bom))) }
    }
    Set-Text (Join-Path $here 'StoreIdentity.txt') '(?m)^(Version\s*=\s*)[\d.]+' ('${1}' + $id.Version)
    Set-Text (Join-Path $here 'ConvertToMarkdown.csproj') '<Version>[\d.]+</Version>' "<Version>$asmVersion</Version>"
}
Write-Host ''
Write-Host ('Done: ' + $msix) -ForegroundColor Green
