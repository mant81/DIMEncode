# Windows 11 smoke test. Neither the test input nor the package is modified.
param(
    [Parameter(Mandatory=$true)][string]$Package,
    [Parameter(Mandatory=$true)][string]$InputMp4
)
$ErrorActionPreference = 'Stop'
$source = (Get-Item -LiteralPath $InputMp4).FullName
$hash = (Get-FileHash -LiteralPath $source).Hash
$engine = Join-Path $Package 'engine'
$mux = Join-Path $engine 'mp4-h264.exe'
$codec = Join-Path $engine 'mf-h264.exe'
$work = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N'))
$video = Join-Path $work 'video.mp4'
$result = Join-Path $work 'result.mp4'
New-Item -ItemType Directory -Path $work | Out-Null
try {
    $probe = & $mux probe $source
    if ($LASTEXITCODE -ne 0 -or $probe -notmatch '^([0-9]+) ([0-9]+)$') { throw 'Probe failed' }
    $frames = [int]$Matches[1]
    $rate = [math]::Floor([double]$Matches[2] * 0.55)
    & $codec encode $source $video $rate | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'DIMEncode H.264 encode failed' }
    & $mux mux $source $video $result
    if ($LASTEXITCODE -ne 0) { throw 'MP4 mux failed' }
    $quality = & $codec quality $source $result
    if ($LASTEXITCODE -ne 0) { throw 'Quality check failed' }
    $scores = $quality -split ' '
    if ($scores.Count -ne 5 -or [int]$scores[0] -ne $frames) { throw 'Frame mismatch' }
    Write-Output "Frames / mean VMAF / mean SSIM / min VMAF / min SSIM = $quality"
    Write-Output "Output bytes = $((Get-Item -LiteralPath $result).Length)"
} finally {
    foreach ($path in @($video,$result)) {
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path }
    }
    [IO.Directory]::Delete($work)
    if ((Get-FileHash -LiteralPath $source).Hash -ne $hash) { throw 'Input changed' }
}
