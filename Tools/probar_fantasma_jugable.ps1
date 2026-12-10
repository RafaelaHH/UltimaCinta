param([switch]$Demo, [switch]$LettersCheck, [ValidateRange(0,4)][int]$Roster = 0, [string]$BuildFolder = "Rescate")
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$exe=Join-Path $root "Builds/$BuildFolder/UltimaCinta.exe"
if (!(Test-Path $exe)) {throw 'Falta la build Fantasma-Jugable.'}
$room='fantasma-'+[guid]::NewGuid().ToString('N').Substring(0,8)
$dir=Join-Path $root "Logs/$room"
[void](New-Item -ItemType Directory -Path $dir)
$clients=@()
function Has([int]$slot,[string]$str){
    $log=Join-Path $dir "player-$slot.log"
    (Test-Path $log) -and (Select-String -SimpleMatch -Path $log -Pattern $str -Quiet)
}
if ($Demo) {
    Add-Type -AssemblyName System.Windows.Forms
    Add-Type 'using System; using System.Runtime.InteropServices; public static class VentanasCinta { [DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr h,int x,int y,int w,int z,bool repaint); [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern bool SetWindowText(IntPtr h,string t); [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); }'
}
try {
    $count=if($Roster){$Roster}else{4}
    foreach($slot in 0..($count-1)){
        $role=if($slot -eq 0){'-ucCreateRoom'}else{'-ucJoinRoom'}
        $options=if($Demo){@('-ucHunterDemo','-force-d3d11','-screen-fullscreen','0','-screen-width','900','-screen-height','460')}elseif($Roster){@('-ucRosterProbe',([string]$Roster),'-batchmode','-nographics')}else{@('-ucPossessionProbe','-batchmode','-nographics')}
        if($LettersCheck){$options+='-ucLettersCheck'}
        $options+=@('-job-worker-count','2',$role,$room,'-logFile',('"' + (Join-Path $dir "player-$slot.log") + '"'))
        $style=if($Demo){'Normal'}else{'Hidden'}
        $clients+=Start-Process -FilePath $exe -ArgumentList $options -WindowStyle $style -PassThru
        if ($slot -eq 0){
            $limit=(Get-Date).AddMinutes(3)
            while(!(Has 0 'adding player')){if((Get-Date) -gt $limit -or $clients[0].HasExited){throw 'El creador no entró a Photon.'};Start-Sleep 1}
        }
    }
    $limit=(Get-Date).AddMinutes(3)
    do {
        if ($Demo){$ready=Has 0 'Creador Poseído'}elseif($LettersCheck){$ready=Has 0 "[Cartas QA] PASS jugadores=$Roster"}elseif($Roster){$ready=Has 0 ("[Plantilla QA] jugadores=$Roster jugadorFantasma=" + ($Roster -eq 4))}else{$ready=(Has 0 '[Posesion QA] PASS') -and (Has 1 '[Posesion QA] PASS') -and (Has 2 '[Posesion QA] PASS') -and (Has 3 '[Posesion QA] PASS')}
        if ($ready){break}
        if((Get-Date) -gt $limit){throw "Prueba sin confirmar. Registros $dir"}
        Start-Sleep 2
    } while($true)
    if($Demo){
        $area=[Windows.Forms.Screen]::PrimaryScreen.WorkingArea
        $w=[int]($area.Width/2);$h=[int]($area.Height/2)
        foreach ($slot in 0..3){
            $clients[$slot].Refresh();$handle=$clients[$slot].MainWindowHandle
            $label=if($slot -eq 0){'TU FANTASMA'}else{"Investigador $slot"}
            [void][VentanasCinta]::SetWindowText($handle,"Última Cinta · $label")
            [void][VentanasCinta]::MoveWindow($handle,$area.Left+($slot%2)*$w,$area.Top+[int][math]::Floor($slot/2)*$h,$w,$h,$true)
        }
        [void][VentanasCinta]::SetForegroundWindow($clients[0].MainWindowHandle)
    }
    "PASS $dir"
} finally {
    if(!$Demo){foreach($p in $clients){if(!$p.HasExited){$p.Kill()}}}
}
