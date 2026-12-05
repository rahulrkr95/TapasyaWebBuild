param([string]$Folder, [string]$OutputName = 'Tapasya-All-Current-Moves.mp4')
$ErrorActionPreference = 'Stop'
if (-not $Folder) { $Folder = (Get-Content "$PSScriptRoot/../Artifacts/CurrentMovesVideo/latest.txt" -Raw).Trim() }
$ffmpeg = Join-Path $PSScriptRoot '../Artifacts/VideoReviewTools/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v7.1.exe'
$proof = Get-Content (Join-Path $Folder 'verification.txt') -Raw
if ($proof -notmatch '^PASS:.*; (\d+) frames') { throw 'Recording did not complete successfully' }
$endMs = [int][Math]::Round([int]$Matches[1] * 1000 / 30)
$chapters = @(Get-Content (Join-Path $Folder 'chapters.tsv') | ForEach-Object {
    $columns = $_ -split "`t"
    [pscustomobject]@{ Start = [int][Math]::Round([double]::Parse($columns[0], [Globalization.CultureInfo]::InvariantCulture) * 1000); Title = $columns[1] }
})
$metadata = [Collections.Generic.List[string]]::new()
$metadata.Add(';FFMETADATA1'); $metadata.Add('title=Tapasya - All Current Player Moves')
for ($i=0; $i -lt $chapters.Count; $i++) {
    $finish = if ($i+1 -lt $chapters.Count) { $chapters[$i+1].Start } else { $endMs }
    $metadata.Add('[CHAPTER]'); $metadata.Add('TIMEBASE=1/1000'); $metadata.Add("START=$($chapters[$i].Start)"); $metadata.Add("END=$finish"); $metadata.Add("title=$($chapters[$i].Title)")
}
$metaPath = Join-Path $Folder 'chapters.ffmeta'
[IO.File]::WriteAllLines($metaPath, $metadata, [Text.UTF8Encoding]::new($false))
$output = Join-Path (Join-Path $PSScriptRoot '../Artifacts/CurrentMovesVideo') $OutputName
& $ffmpeg -hide_banner -loglevel warning -y -i (Join-Path $Folder 'all-current-moves.mp4') -i $metaPath -map 0:v:0 -map_metadata 1 -map_chapters 1 -c copy -movflags +faststart $output
if ($LASTEXITCODE) { throw 'Video packaging failed' }
& $ffmpeg -hide_banner -loglevel error -i $output -f null -
if ($LASTEXITCODE) { throw 'Video decode failed' }
& $ffmpeg -hide_banner -loglevel error -y -i $output -vf 'fps=1/8,scale=384:-1,tile=4x4' -frames:v 1 (Join-Path $Folder 'contact-sheet.jpg')
if ($LASTEXITCODE) { throw 'Contact sheet failed' }
Write-Output "$output | $($endMs/1000) seconds | $($chapters.Count) chapters | decode verified"
