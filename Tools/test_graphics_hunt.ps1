param([int]$Width=960,[int]$Height=540,[string]$Build='V2-08-Ecos-QA')
$ErrorActionPreference='Stop'
$project=Split-Path -Parent $PSScriptRoot
$player=Join-Path $project "Builds/$Build/UltimaCinta.exe"
$room='archivo-'+[guid]::NewGuid().ToString('N').Substring(0,10)
$folder=Join-Path $project "Logs/$room"
[void](New-Item -ItemType Directory -Path $folder)
$clients=@()
function OpenPlayer([int]$slot){
    $switch=if($slot -eq 0){'-ucCreateRoom'}else{'-ucJoinRoom'}
    $log=Join-Path $folder "player-$slot.log"
    Start-Process -FilePath $player -ArgumentList @('-force-d3d11','-screen-fullscreen','0','-screen-width',$Width,'-screen-height',$Height,'-job-worker-count','2','-ucGraphicsProbe',$switch,$room,'-logFile',('"'+$log+'"')) -WindowStyle Hidden -PassThru
}
function Has([int]$slot,[string]$pattern){
    $log=Join-Path $folder "player-$slot.log"
    (Test-Path -LiteralPath $log) -and (Select-String -LiteralPath $log -Pattern $pattern -Quiet)
}
try {
    Write-Output "Prueba gráfica en $folder"
    $clients+=OpenPlayer 0
    $deadline=(Get-Date).AddMinutes(3)
    while(!(Has 0 'adding player')){if($clients[0].HasExited -or (Get-Date) -gt $deadline){throw 'El creador no pudo entrar en Photon.'}; Start-Sleep 2}
    foreach($i in 1..3){$clients+=OpenPlayer $i}
    $deadline=(Get-Date).AddMinutes(5)
    while((Get-Date) -lt $deadline){
        foreach($client in $clients){if($client.HasExited){throw 'Un cliente terminó durante la prueba.'}}
        $pending=@(0..3 | Where-Object {!(Has $_ '\[QA-GFX\] PASS')})
        if(!$pending.Count){
            Start-Sleep 2
            Get-ChildItem $folder -Filter '*.log' | Select-String -Pattern '\[QA-GFX\] PASS|equipo del cadáver recuperado' | % Line
            return
        }
        Start-Sleep 2
    }
    throw 'La prueba no alcanzó todas las comprobaciones. Revisar registros.'
} finally {
    foreach($client in $clients){if(!$client.HasExited){$client.Kill()};$client.Dispose()}
}
