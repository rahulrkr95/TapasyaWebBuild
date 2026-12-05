param([string]$Folder,[int[]]$Speeds=@(1,2))
$ErrorActionPreference='Stop'
$root=Join-Path $PSScriptRoot '../Artifacts/AllMovesHitAreas'
if(!$Folder){$Folder=(Get-Content (Join-Path $root 'latest.txt') -Raw).Trim()}
$proof=Get-Content (Join-Path $Folder 'verification.txt') -Raw
if(!$proof.StartsWith('PASS:')){throw 'Recording has not passed verification'}
$ffmpeg=Join-Path $PSScriptRoot '../Artifacts/VideoReviewTools/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v7.1.exe'
$source=Join-Path $Folder 'all-attacks-hitboxes.mp4'
$events=Import-Csv (Join-Path $Folder 'events.csv')
$duration=([double]($events | Select-Object -Last 1).frame+1)/30
$chapters=@(Get-Content (Join-Path $Folder 'chapters.tsv') | ForEach-Object { $c=$_ -split "`t",2; [pscustomobject]@{Time=[double]::Parse($c[0],[Globalization.CultureInfo]::InvariantCulture);Title=$c[1]} })
foreach($speed in $Speeds){
    $meta=[Collections.Generic.List[string]]::new();$meta.Add(';FFMETADATA1');$meta.Add('title=Tapasya - Current Arena attacks with hitboxes')
    for($i=0;$i -lt $chapters.Count;$i++){
        $end=if($i+1 -lt $chapters.Count){$chapters[$i+1].Time}else{$duration}
        $meta.Add('[CHAPTER]');$meta.Add('TIMEBASE=1/1000');$meta.Add('START='+[int][Math]::Round($chapters[$i].Time*1000*$speed));$meta.Add('END='+[int][Math]::Round($end*1000*$speed));
        $meta.Add('title='+$chapters[$i].Title.Replace('\','\\').Replace('=','\=').Replace(';','\;').Replace('#','\#'))
    }
    $metaPath=Join-Path $Folder "chapters-$speed.ffmeta";[IO.File]::WriteAllLines($metaPath,$meta,[Text.UTF8Encoding]::new($false))
    if($speed -eq 1){
        $output=Join-Path $Folder 'all-moves-hit-areas.mp4'
        & $ffmpeg -hide_banner -loglevel warning -y -i $source -i $metaPath -map 0:v:0 -map_metadata 1 -map_chapters 1 -c copy -movflags +faststart $output
    }else{
        $output=Join-Path $Folder 'all-moves-hit-areas-slow.mp4'
        & $ffmpeg -hide_banner -loglevel warning -y -i $source -i $metaPath -map 0:v:0 -map_metadata 1 -map_chapters 1 -vf 'setpts=2*PTS' -r 30 -c:v libx264 -preset fast -crf 20 -pix_fmt yuv420p -movflags +faststart $output
    }
    if($LASTEXITCODE){throw 'Video finalization failed'}
    & $ffmpeg -hide_banner -v error -i $output -f null -
    if($LASTEXITCODE){throw 'Final video decode failed'}
    Write-Output "$output ($([Math]::Round($duration*$speed,1)) seconds, $($chapters.Count) chapters)"
}
$guide=[Collections.Generic.List[string]]::new();$guide.Add('# Current Arena attacks with hitboxes');$guide.Add('');$guide.Add('Red outlines show active damage queries. Arena ground and aerial chains use the current attack requests. Narayanastra applies direct target damage.');$guide.Add('');
foreach($chapter in $chapters){$guide.Add(('{0:00}:{1:00} — {2}' -f [int][Math]::Floor($chapter.Time/60),[int][Math]::Floor($chapter.Time%60),$chapter.Title))}
[IO.File]::WriteAllLines((Join-Path $Folder 'move-index.md'),$guide,[Text.UTF8Encoding]::new($false))
