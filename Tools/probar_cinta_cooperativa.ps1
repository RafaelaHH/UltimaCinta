param(
    [string]$Player = 'Builds/V2-11-Rebobinado-QA/UltimaCinta.exe',
    [string]$Logs = 'Logs'
)
$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path -LiteralPath $Player).Path
$room = 'cinta-' + [Guid]::NewGuid().ToString('N').Substring(0,12)
$folder = (New-Item -ItemType Directory -Path (Join-Path $Logs $room)).FullName
$clients = @()

function Start-Client([int]$slot) {
    $role = if ($slot -eq 0) { '-ucCreateRoom' } else { '-ucJoinRoom' }
    $log = Join-Path $folder "player-$slot.log"
    $options = @('-force-d3d11','-screen-fullscreen','0','-screen-width','640','-screen-height','360',
        '-job-worker-count','2','-ucTapeProbe',$role,$room,'-logFile',('"' + $log + '"'))
    Start-Process -FilePath $exe -ArgumentList $options -WindowStyle Normal -PassThru
}

function Seen([int]$slot,[string]$pattern) {
    $log = Join-Path $folder "player-$slot.log"
    (Test-Path -LiteralPath $log) -and (Select-String -LiteralPath $log -Pattern $pattern -Quiet)
}

try {
    Write-Output "Registros de la sala $room en $folder"
    $clients += Start-Client 0
    $deadline = (Get-Date).AddMinutes(3)
    while (!(Seen 0 'adding player')) {
        if ($clients[0].HasExited -or (Get-Date) -gt $deadline) { throw "El creador no entró en Photon." }
        Start-Sleep -Seconds 2
    }
    foreach ($slot in 1..3) {
        $clients += Start-Client $slot
        $deadline = (Get-Date).AddSeconds(55)
        while (!(Seen $slot 'adding player')) {
            if ($clients[$slot].HasExited -or (Get-Date) -gt $deadline) {
                if (!$clients[$slot].HasExited) { $clients[$slot].Kill(); $clients[$slot].WaitForExit() }
                $clients[$slot].Dispose()
                $clients[$slot] = Start-Client $slot
                $deadline = (Get-Date).AddSeconds(70)
                while (!(Seen $slot 'adding player')) {
                    if ($clients[$slot].HasExited -or (Get-Date) -gt $deadline) { throw "El cliente $slot no entró en Photon." }
                    Start-Sleep -Seconds 2
                }
                break
            }
            Start-Sleep -Seconds 2
        }
    }

    $deadline = (Get-Date).AddMinutes(4)
    $remaining = @(0..3)
    while ($remaining.Count -gt 0 -and (Get-Date) -lt $deadline) {
        $remaining = @(0..3 | Where-Object { !(Seen $_ 'QA Cinta online.*etapa=3') })
        if ($remaining.Count -eq 0) { break }
        foreach ($slot in $remaining) { if ($clients[$slot].HasExited) { throw "Terminó el cliente $slot." } }
        Start-Sleep -Seconds 2
    }
    if ($remaining.Count -gt 0) { throw "La etapa final no se replicó a todos los clientes." }
    Get-ChildItem -LiteralPath $folder -Filter '*.log' | Select-String 'QA Cinta online.*etapa=3'
    Write-Output 'PASS: cuatro clientes gráficos observaron la pieza recuperada.'
}
finally {
    foreach ($client in $clients) {
        if (!$client.HasExited) {
            [void]$client.CloseMainWindow()
            if (!$client.WaitForExit(2500)) { $client.Kill() }
        }
        $client.Dispose()
    }
}
