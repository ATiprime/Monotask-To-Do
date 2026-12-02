$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.IO.Compression.FileSystem

$root = $PSScriptRoot
$dist = Join-Path $root "dist"
$keys = Join-Path $root "keys"
$keystore = Join-Path $keys "monotask-release.jks"
$passwordFile = Join-Path $keys "password.txt"

function Find-Jdk {
    $candidates = @($env:JAVA_HOME)
    $local = Join-Path $env:LOCALAPPDATA "Android\jdk17"
    if (Test-Path -LiteralPath $local) {
        $candidates += (Get-ChildItem -LiteralPath $local -Directory -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName })
    }
    foreach ($base in @($env:ProgramFiles, ${env:ProgramFiles(x86)})) {
        if (-not $base) { continue }
        foreach ($vendor in @("Eclipse Adoptium", "Microsoft", "Java")) {
            $dir = Join-Path $base $vendor
            if (Test-Path -LiteralPath $dir) {
                $candidates += (Get-ChildItem -LiteralPath $dir -Directory -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName })
            }
        }
    }
    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path -LiteralPath (Join-Path $candidate "bin\javac.exe"))) {
            return $candidate
        }
    }
    throw "JDK 17 not found. Set JAVA_HOME to a JDK with javac.exe."
}

function Find-Sdk {
    $candidates = @($env:ANDROID_HOME, $env:ANDROID_SDK_ROOT,
        (Join-Path $env:LOCALAPPDATA "Android\Sdk"), "C:\Android\Sdk")
    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path -LiteralPath (Join-Path $candidate "platforms"))) {
            return $candidate
        }
    }
    throw "Android SDK not found. Set ANDROID_HOME."
}

$jdk = Find-Jdk
$sdk = Find-Sdk
$bt = Join-Path $sdk "build-tools\34.0.0"
$androidJar = Join-Path $sdk "platforms\android-34\android.jar"
if (-not (Test-Path -LiteralPath (Join-Path $bt "aapt2.exe"))) { throw "build-tools 34.0.0 not found." }
if (-not (Test-Path -LiteralPath $androidJar)) { throw "android-34 platform not found." }

$env:JAVA_HOME = $jdk
$env:PATH = (Join-Path $jdk "bin") + ";" + $bt + ";" + $env:PATH

if (-not (Test-Path -LiteralPath $keystore)) {
    New-Item -ItemType Directory -Force -Path $keys | Out-Null
    $password = [Guid]::NewGuid().ToString("N").Substring(0, 24)
    [IO.File]::WriteAllText($passwordFile, $password, (New-Object Text.UTF8Encoding($false)))
    & (Join-Path $jdk "bin\keytool.exe") -genkeypair -v -keystore $keystore -alias monotask `
        -keyalg RSA -keysize 2048 -validity 10950 -storepass $password -keypass $password `
        -dname "CN=Monotask, OU=Mobile, O=Monotask, L=Local, ST=Local, C=CN" `
        -noprompt | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "keytool failed." }
} elseif (-not (Test-Path -LiteralPath $passwordFile)) {
    throw "Signing key password file is missing: $passwordFile"
}
$storePassword = (Get-Content -LiteralPath $passwordFile -Raw).Trim()

function Add-ZipFile($zip, [string]$entryName, [string]$filePath) {
    $existing = $zip.GetEntry($entryName)
    if ($existing) { $existing.Delete() }
    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
        $zip, $filePath, $entryName, [IO.Compression.CompressionLevel]::Optimal
    ) | Out-Null
}

function Build-App([string]$name, [string]$manifest) {
    $work = Join-Path $root "build\$name"
    if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $work | Out-Null

    # Flatten web assets as mt__<folder>__<file>, matching LocalServer's mapping.
    $assets = Join-Path $work "assets"
    New-Item -ItemType Directory -Force -Path $assets | Out-Null
    foreach ($folder in @("shared", $name)) {
        $base = Join-Path $root "web\$folder"
        Get-ChildItem -LiteralPath $base -Recurse -File | ForEach-Object {
            $relative = $_.FullName.Substring($base.Length + 1).Replace("\", "/").Replace("/", "__")
            $entry = "mt__" + $folder + "__" + $relative
            Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $assets $entry)
        }
    }

    $res = Join-Path $work "res"
    Copy-Item -LiteralPath (Join-Path $root "res\$name") -Destination $res -Recurse

    & (Join-Path $bt "aapt2.exe") compile --dir $res -o (Join-Path $work "res.zip")
    if ($LASTEXITCODE -ne 0) { throw "aapt2 compile failed for $name" }

    & (Join-Path $bt "aapt2.exe") link -o (Join-Path $work "unsigned.apk") `
        -I $androidJar --manifest (Join-Path $root $manifest) -R (Join-Path $work "res.zip") --auto-add-overlay
    if ($LASTEXITCODE -ne 0) { throw "aapt2 link failed for $name" }

    $sources = @()
    $sources += Get-ChildItem -LiteralPath (Join-Path $root "src\com\monotask\shell") -Filter *.java -File
    $sources += Get-ChildItem -LiteralPath (Join-Path $root "src\com\monotask\$name") -Filter *.java -File
    $classes = Join-Path $work "classes"
    New-Item -ItemType Directory -Force -Path $classes | Out-Null
    $sourcePaths = $sources | ForEach-Object { $_.FullName }
    & (Join-Path $jdk "bin\javac.exe") -encoding UTF-8 -source 8 -target 8 `
        -bootclasspath $androidJar -classpath $androidJar -d $classes $sourcePaths
    if ($LASTEXITCODE -ne 0) { throw "javac failed for $name" }

    $classesJar = Join-Path $work "classes.jar"
    & (Join-Path $jdk "bin\jar.exe") cf $classesJar -C $classes .
    if ($LASTEXITCODE -ne 0) { throw "jar failed for $name" }

    $dexDir = Join-Path $work "dex"
    New-Item -ItemType Directory -Force -Path $dexDir | Out-Null
    & (Join-Path $bt "d8.bat") --release --lib $androidJar --min-api 23 --output $dexDir $classesJar
    if ($LASTEXITCODE -ne 0) { throw "d8 failed for $name" }

    $unsigned = Join-Path $work "unsigned.apk"
    $zip = [IO.Compression.ZipFile]::Open($unsigned, "Update")
    try {
        Add-ZipFile $zip "classes.dex" (Join-Path $dexDir "classes.dex")
        Get-ChildItem -LiteralPath $assets -Recurse -File | ForEach-Object {
            Add-ZipFile $zip ("assets/" + $_.Name) $_.FullName
        }
    } finally {
        $zip.Dispose()
    }

    $aligned = Join-Path $work "aligned.apk"
    & (Join-Path $bt "zipalign.exe") -f -p 4 $unsigned $aligned
    if ($LASTEXITCODE -ne 0) { throw "zipalign failed for $name" }

    New-Item -ItemType Directory -Force -Path $dist | Out-Null
    $output = Join-Path $dist ("Monotask-" + $name + "-1.1.apk")
    & (Join-Path $bt "apksigner.bat") sign --ks $keystore --ks-key-alias monotask `
        --ks-pass ("pass:" + $storePassword) --key-pass ("pass:" + $storePassword) `
        --out $output $aligned
    if ($LASTEXITCODE -ne 0) { throw "apksigner failed for $name" }

    & (Join-Path $bt "apksigner.bat") verify --print-certs $output | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "apksigner verify failed for $name" }
    Write-Host ("Built " + $output)
}

Build-App "weeder" "manifest-weeder.xml"
Build-App "quick" "manifest-quick.xml"
Write-Host "APK output directory: $dist"
