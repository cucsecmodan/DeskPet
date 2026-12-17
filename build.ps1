param(
    [string]$Output = "bin\CloudPet.exe",
    [switch]$WithCutout,
    [switch]$Test
)
$ErrorActionPreference = "Stop"
Push-Location $PSScriptRoot
try {
    $fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
    if (!(Test-Path "$fx\csc.exe")) { throw "Install .NET Framework 4.8 on 64-bit Windows." }
    $target = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'bin'))
    New-Item -ItemType Directory -Force $target | Out-Null
    $resources = Get-ChildItem assets -File | Where-Object Extension -In '.xaml','.png' |
        ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
    $sources = (Get-ChildItem src -Filter *.cs -File).FullName
    & "$fx\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 "/out:$Output" @resources `
        "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\PresentationFramework.dll" `
        "/r:$fx\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Drawing.dll `
        /r:System.Windows.Forms.dll /r:System.Xml.Linq.dll @sources
    if ($LASTEXITCODE) { throw "C# build failed." }

    if ($WithCutout) {
        $target = Split-Path (Resolve-Path $Output).Path
        $model = Join-Path $target 'u2netp.onnx'
        $sha = '309C8469258DDA742793DCE0EBEA8E6DD393174F89934733ECC8B14C76F4DDD8'
        if (!(Test-Path $model)) {
            $uri = 'https://github.com/danielgatis/rembg/releases/download/v0.0.0/u2netp.onnx'
            Invoke-WebRequest -UseBasicParsing -Uri $uri -OutFile "$model.tmp"
            if ((Get-FileHash "$model.tmp").Hash -ne $sha) { throw "Invalid model download." }
            Move-Item -LiteralPath "$model.tmp" -Destination $model
        }
        if ((Get-FileHash $model).Hash -ne $sha) { throw "Invalid u2netp.onnx checksum." }
        & python -m PyInstaller --noconfirm --distpath $target tools/cutout/cutout.spec
        if ($LASTEXITCODE) { throw "Cutout build failed." }
    }

    if ($Test) {
        $proc = Start-Process -FilePath (Resolve-Path $Output).Path -ArgumentList '--test' -WindowStyle Hidden -PassThru -Wait
        if ($proc.ExitCode -ne 0) {
            if (Test-Path test-error.txt) { Get-Content test-error.txt }
            throw "Tests failed with exit code $($proc.ExitCode)."
        }
        Write-Host "DeskPet checks passed."
    }
} finally {
    Pop-Location
}
