param([Parameter(Mandatory)][string]$FirstTake,[string]$ResumeTake)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../Artifacts/SeparateCombatVideos'))
if(!$ResumeTake){$ResumeTake=Get-Content (Join-Path $root 'latest.txt')}
$resumeProof=Get-Content (Join-Path $ResumeTake 'verification.txt') -Raw
if(!$resumeProof.StartsWith('PASS:')){throw 'Resume capture did not pass'}
$unarmedProof=Get-Content (Join-Path $FirstTake 'unarmed-verification.txt') -Raw
if(!$unarmedProof.StartsWith('PASS:')){throw 'Unarmed capture did not pass'}
$events=Import-Csv (Join-Path $FirstTake 'events.csv')
$cut=$events | Where-Object {$_.mode -eq 'ARMED' -and $_.path -eq 'HUD BUTTONS' -and $_.event -like 'BEGIN Mountain breaker*'} | Select-Object -First 1
if(!$cut){throw 'Verified-prefix boundary not found'}
$cutFrame=[int]$cut.videoFrame
$prefixPasses=@($events | Where-Object {$_.mode -eq 'ARMED' -and $_.event -eq 'ENTRY PASS' -and [int]$_.videoFrame -le $cutFrame})
$resumePasses=@(Import-Csv (Join-Path $ResumeTake 'events.csv') | Where-Object {$_.mode -eq 'ARMED' -and $_.event -eq 'ENTRY PASS'})
if($prefixPasses.Count -ne 32 -or $resumePasses.Count -ne 8){throw 'Unexpected verified action count'}
$allPasses=@($prefixPasses)+@($resumePasses)
foreach($path in @('KEYBOARD + MOUSE','HUD BUTTONS')){
    if(@($allPasses | Where-Object {$_.path -eq $path}).Count -ne 20){throw "Incomplete $path armed coverage"}
}
$armedProof=Get-Content (Join-Path $ResumeTake 'armed-verification.txt') -Raw
if($armedProof -notmatch 'Frames=(\d+)'){throw 'Resume frame count missing'}
$totalFrames=$cutFrame+[int]$Matches[1]
$final=Join-Path $root 'Complete'
[IO.Directory]::CreateDirectory($final) | Out-Null
$ffmpeg=Join-Path $PSScriptRoot '../Artifacts/VideoReviewTools/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v7.1.exe'
$prefixVideo=Join-Path $FirstTake 'armed-all-moves.mp4'
$resumeVideo=Join-Path $ResumeTake 'armed-all-moves.mp4'
$armedVideo=Join-Path $final 'armed-all-moves.mp4'
$filter="[0:v]trim=end_frame=$cutFrame,setpts=PTS-STARTPTS[prefix];[1:v]setpts=PTS-STARTPTS[resume];[prefix][resume]concat=n=2:v=1:a=0[joined]"
& $ffmpeg -hide_banner -loglevel warning -y -i $prefixVideo -i $resumeVideo -filter_complex $filter -map '[joined]' -an -c:v libx264 -preset veryfast -crf 18 -pix_fmt yuv420p -r 30 $armedVideo
if($LASTEXITCODE){throw 'Armed assembly failed'}
$chapters=[Collections.Generic.List[string]]::new()
foreach($line in Get-Content (Join-Path $FirstTake 'armed-chapters.tsv')){
    $columns=$line -split "`t",2
    $time=[double]::Parse($columns[0],[Globalization.CultureInfo]::InvariantCulture)
    if($time -lt $cutFrame/30){$chapters.Add($line)}
}
foreach($line in Get-Content (Join-Path $ResumeTake 'armed-chapters.tsv')){
    $columns=$line -split "`t",2
    $time=[double]::Parse($columns[0],[Globalization.CultureInfo]::InvariantCulture)+$cutFrame/30
    $chapters.Add($time.ToString('R',[Globalization.CultureInfo]::InvariantCulture)+"`t"+$columns[1])
}
if($chapters.Count -ne 40){throw 'Armed chapter coverage incomplete'}
[IO.File]::WriteAllLines((Join-Path $final 'armed-chapters.tsv'),$chapters,[Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllText((Join-Path $final 'armed-verification.txt'),"PASS: 40 armed entries verified through keyboard/mouse and HUD. Frames=$totalFrames; camera orbit=0 degrees.")
foreach($file in @('unarmed-all-moves.mp4','unarmed-verification.txt','unarmed-chapters.tsv')){Copy-Item -LiteralPath (Join-Path $FirstTake $file) -Destination (Join-Path $final $file) -Force}
$report=@("PASS: Separate unarmed and armed videos. 15 unarmed entries and 40 armed entries verified; keyboard/mouse and HUD paths; camera orbit=0 degrees.","First take: $FirstTake","Armed prefix ends at frame $cutFrame, before the unsuccessful HUD combo attempt.","Remaining 8 armed HUD entries: $ResumeTake","Armed output frames: $totalFrames")
[IO.File]::WriteAllLines((Join-Path $final 'verification.txt'),$report,[Text.UTF8Encoding]::new($false))
& "$PSScriptRoot/FinalizeCombatVideos.ps1" -Folder $final
if($LASTEXITCODE){throw 'Final video validation failed'}
foreach($mode in @('unarmed','armed')){
    & $ffmpeg -hide_banner -loglevel error -y -i (Join-Path $root "$mode-all-moves.mp4") -vf 'fps=1/15,scale=320:180,tile=4x3' -frames:v 1 (Join-Path $root "$mode-contact-sheet.png")
}
[IO.File]::WriteAllText((Join-Path $root 'latest.txt'),$final)
Write-Output $report
