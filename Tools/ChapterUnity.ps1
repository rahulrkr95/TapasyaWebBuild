param([string]$Code,[string]$Command='eval')
$descriptor = Get-Content "$PSScriptRoot/../Library/Pipeline/.unity-pipeline-port" -Raw | ConvertFrom-Json
$parameters = if ($Command -eq 'eval') { @{code=$Code;timeout=60000} } else { @{} }
$body = @{command=$Command;parameters=$parameters;timeout=60000} | ConvertTo-Json -Depth 10
Invoke-RestMethod "http://127.0.0.1:$($descriptor.port)/api/exec" -Method Post -Headers @{Authorization="Bearer $($descriptor.evalToken)"} -ContentType 'application/json' -Body ([System.Text.Encoding]::UTF8.GetBytes($body)) -TimeoutSec 70 | ConvertTo-Json -Depth 15
