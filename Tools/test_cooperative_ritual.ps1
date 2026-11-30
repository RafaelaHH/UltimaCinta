param([switch]$HostDeparture)
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$player = Join-Path $project 'Builds/V2-08-Archivo-QA/UltimaCinta.exe'
if (!(Test-Path -LiteralPath $player)) { throw "Falta la build de desarrollo V2-08-Archivo-QA." }
$room = 'v208-' + [Guid]::NewGuid().ToString('N').Substring(0,12)
$folder = Join-Path $project "Logs/$room"
[void](New-Item -ItemType Directory -Path $folder)
$clients = @()
function Start-Client([int]$slot) {
    $role = if ($slot -eq 0) { '-ucCreateRoom' } else { '-ucJoinRoom' }
    $log = Join-Path $folder "player-$slot.log"
    $options = @('-batchmode','-nographics','-job-worker-count','1','-ucRitualProbe',$role,$room,'-logFile',('"' + $log + '"'))
    Start-Process -FilePath $player -ArgumentList $options -WindowStyle Hidden -PassThru
}
function Seen([int]$slot,[string]$pattern) {
    $log = Join-Path $folder "player-$slot.log"
    (Test-Path -LiteralPath $log) -and (Select-String -LiteralPath $log -Pattern $pattern -Quiet)
}
try {
    Write-Output "Sala $room, registros $folder"
    $clients += Start-Client 0
    $deadline = (Get-Date).AddMinutes(3)
    while (!(Seen 0 'adding player')) {
        if ($clients[0].HasExited -or (Get-Date) -gt $deadline) { throw "El creador no entró en Photon." }
        Start-Sleep -Seconds 2
    }
    foreach ($slot in 1..3) { $clients += Start-Client $slot }
    $removed = $false
    $sample = [Diagnostics.Stopwatch]::StartNew()
    $samplePath = Join-Path $folder 'process-metrics.csv'
    $sampleBuffer = [Collections.Generic.List[object]]::new()
    $deadline = (Get-Date).AddMinutes(6)
    while ((Get-Date) -lt $deadline) {
        if ($HostDeparture -and !$removed -and (Seen 0 'QA V208.*cacería ritual activa')) {
            $clients[0].Kill()
            $removed = $true
            Write-Output 'Creador desconectado durante la cacería.'
        }
        $survivors = if ($removed) { 1..3 } else { 0..3 }
        foreach ($slot in $survivors) {
            $client = $clients[$slot]
            if ($client.HasExited) { continue }
            $client.Refresh()
            $sampleBuffer.Add([pscustomobject]@{
                seconds = [Math]::Round($sample.Elapsed.TotalSeconds, 2)
                slot = $slot
                cpuSeconds = $client.TotalProcessorTime.TotalSeconds
                workingSetMiB = [Math]::Round($client.WorkingSet64 / 1MB, 1)
            })
        }
        $pending = @($survivors | Where-Object { !(Seen $_ 'final victoria=True, ofrendas=3, velas=3, oleada=3') })
        if ($pending.Count -eq 0) {
            if ($HostDeparture -and !$removed) { throw 'El ritual terminó antes de probar la migración.' }
            Write-Output "PASS: victoria compartida por $($survivors.Count) clientes."
            return
        }
        foreach ($slot in $survivors) { if ($clients[$slot].HasExited) { throw "Terminó el cliente $slot." } }
        Start-Sleep -Seconds 2
    }
    throw 'Se agotó el tiempo de la prueba de ritual.'
} finally {
    if ($sampleBuffer) { $sampleBuffer | Export-Csv -LiteralPath $samplePath -NoTypeInformation }
    foreach ($client in $clients) { if (!$client.HasExited) { $client.Kill() }; $client.Dispose() }
}

