param([string]$Folder,[ValidateSet('unarmed','armed')][string[]]$Modes=@('unarmed','armed'))
$ErrorActionPreference='Stop'
if(!$Folder){$Folder=Get-Content "$PSScriptRoot/../Artifacts/SeparateCombatVideos/latest.txt"}
$ffmpeg=Join-Path $PSScriptRoot '../Artifacts/VideoReviewTools/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v7.1.exe'
$outputRoot=Join-Path $PSScriptRoot '../Artifacts/SeparateCombatVideos'
foreach($mode in $Modes){
    $proof=Get-Content (Join-Path $Folder "$mode-verification.txt") -Raw
    if(!$proof.StartsWith('PASS:')){throw "Unverified $mode video"}
    if($proof -notmatch 'Frames=(\d+)'){throw "Missing frame count for $mode"}
    $endMs=[int][Math]::Round([int]$Matches[1]*1000/30)
    $chapters=@(Get-Content (Join-Path $Folder "$mode-chapters.tsv") | ForEach-Object {
        $columns=$_ -split "`t",2
        [pscustomobject]@{Start=[int][Math]::Round([double]::Parse($columns[0],[Globalization.CultureInfo]::InvariantCulture)*1000);Title=$columns[1]}
    })
    $metadata=[Collections.Generic.List[string]]::new()
    $metadata.Add(';FFMETADATA1')
    $metadata.Add("title=Tapasya - $mode moves - fixed camera")
    for($i=0;$i -lt $chapters.Count;$i++){
        $chapterEnd=if($i+1 -lt $chapters.Count){$chapters[$i+1].Start}else{$endMs}
        $metadata.Add('[CHAPTER]');$metadata.Add('TIMEBASE=1/1000')
        $metadata.Add("START=$($chapters[$i].Start)");$metadata.Add("END=$chapterEnd")
        $metadata.Add('title='+$chapters[$i].Title.Replace('\','\\').Replace('=','\=').Replace(';','\;').Replace('#','\#'))
    }
    $metaPath=Join-Path $Folder "$mode-chapters.ffmeta"
    [IO.File]::WriteAllLines($metaPath,$metadata,[Text.UTF8Encoding]::new($false))
    $source=Join-Path $Folder "$mode-all-moves.mp4"
    $destination=Join-Path $outputRoot "$mode-all-moves.mp4"
    & $ffmpeg -hide_banner -loglevel warning -y -i $source -i $metaPath -map 0:v:0 -map_metadata 1 -map_chapters 1 -c copy -movflags +faststart $destination
    if($LASTEXITCODE){throw "Failed to finalize $mode"}
    & $ffmpeg -hide_banner -v error -i $destination -f null -
    if($LASTEXITCODE){throw "Failed to decode $mode"}
    Write-Output "$mode video: $destination ($([Math]::Round($endMs/1000,2)) seconds; $($chapters.Count) chapters)"
}
