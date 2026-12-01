param([ValidateSet(1,2,4)][int]$Players=2,[string]$Build='V2-08-Ecos-QA',[switch]$Possession)
$ErrorActionPreference='Stop'
$project=Split-Path -Parent $PSScriptRoot
$exe=Join-Path $project "Builds/$Build/UltimaCinta.exe"
if (!(Test-Path -LiteralPath $exe)){throw "Falta la build de prueba: $exe"}
$room='taller-'+[guid]::NewGuid().ToString('N').Substring(0,8)
$folder=Join-Path $project "Logs/$room"
[void](New-Item -ItemType Directory -Path $folder)
$clients=@()
[string[]]$probeArgs=if($Possession){@('-ucPossessionProbe')}else{@('-ucTallerPlayers',$Players)}
$pass=if($Possession){'\[Posesion QA\] PASS'}else{'\[Taller red\] PASS'}
function Seen([int]$index,[string]$pattern){
    $path=Join-Path $folder "cliente-$index.log"
    (Test-Path -LiteralPath $path) -and (Select-String -LiteralPath $path -Pattern $pattern -Quiet)
}
try {
    Write-Output "Prueba de $Players jugadores en $folder"
    for($i=0;$i -lt $Players;$i++){
        $mode=if($i -eq 0){'-ucCreateRoom'}else{'-ucJoinRoom'}
        $path=Join-Path $folder "cliente-$i.log"
        $clients+=Start-Process -FilePath $exe -ArgumentList ($probeArgs+@('-batchmode','-nographics','-job-worker-count','1',$mode,$room,'-logFile',('"'+$path+'"'))) -PassThru -WindowStyle Hidden
        if($i -eq 0){
            $limit=(Get-Date).AddMinutes(3)
            while(!(Seen 0 'adding player')){
                if($clients[0].HasExited -or (Get-Date) -gt $limit){throw "No se creó la sala $room"}
                Start-Sleep 2
            }
        }
    }
    $limit=(Get-Date).AddMinutes(5)
    do {
        $pending=@(0..($Players-1) | Where-Object {!(Seen $_ $pass)})
        if(!$pending.Count){
            Get-ChildItem $folder -Filter '*.log' | Select-String $pass | ForEach-Object Line
            return
        }
        if($clients.Where({$_.HasExited}).Count){throw 'Un cliente salió antes de terminar el puzle.'}
        Start-Sleep 2
    }while((Get-Date) -lt $limit)
    throw "Sintonización incompleta en $room."
}finally{
    foreach($client in $clients){if(!$client.HasExited){$client.Kill()};$client.Dispose()}
}
