param([Parameter(Mandatory=$true)][string]$CodePath)
$code=Get-Content -LiteralPath $CodePath -Raw
$request=@{type='execute';code=$code;strict_json=$true}|ConvertTo-Json -Compress -Depth 8
$client=[System.Net.Sockets.TcpClient]::new()
$client.Connect('127.0.0.1',9876)
$stream=$client.GetStream()
$stream.ReadTimeout=180000
$payload=[System.Text.Encoding]::UTF8.GetBytes($request+[char]0)
$stream.Write($payload,0,$payload.Length)
$memory=[System.IO.MemoryStream]::new()
$buffer=New-Object byte[] 65536
while($true){$count=$stream.Read($buffer,0,$buffer.Length);if($count -eq 0){break};$end=[Array]::IndexOf($buffer,[byte]0,0,$count);if($end -ge 0){$memory.Write($buffer,0,$end);break};$memory.Write($buffer,0,$count)}
[System.Text.Encoding]::UTF8.GetString($memory.ToArray())
$client.Dispose()
