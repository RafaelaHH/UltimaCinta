param([switch]$Altares)
$ErrorActionPreference='Stop'
$room='trio-'+[guid]::NewGuid().ToString('N').Substring(0,8)
$dir=(New-Item -ItemType Directory "Logs/$room").FullName
Add-Type -AssemblyName System.Windows.Forms
Add-Type 'using System;using System.Runtime.InteropServices;public static class TrioWindows{[DllImport("user32.dll",CharSet=CharSet.Unicode)]public static extern bool SetWindowText(IntPtr h,string t);[DllImport("user32.dll")]public static extern bool MoveWindow(IntPtr h,int x,int y,int w,int height,bool repaint);[DllImport("user32.dll")]public static extern bool SetForegroundWindow(IntPtr h);}'
$clients=@()
foreach($slot in 0..2){
    $argsGame=@('-ucRosterProbe','3','-force-d3d11','-screen-fullscreen','0','-screen-width','780','-screen-height','440','-job-worker-count','2')
    if($Altares){$argsGame+='-ucAltarShowcase'}
    if($slot){$argsGame+=@('-ucCompanion',$slot,'-ucJoinRoom')}else{$argsGame+='-ucCreateRoom'}
    $argsGame+=@($room,'-logFile',('"' + "$dir/player-$slot.log" + '"'))
    $exe=if($Altares){'Builds/Altares/UltimaCinta.exe'}else{'Builds/Trio/UltimaCinta.exe'}
    $clients+=Start-Process $exe -ArgumentList $argsGame -WindowStyle Normal -PassThru
    $limit=(Get-Date).AddMinutes(3)
    while(!(Test-Path "$dir/player-$slot.log") -or !(Select-String 'adding player' "$dir/player-$slot.log" -Quiet)){
        if((Get-Date) -gt $limit -or $clients[$slot].HasExited){throw "Problema de conexión en $slot"}
        Start-Sleep 1
    }
}
$limit=(Get-Date).AddMinutes(3)
while(!(Select-String 'jugadores=3' "$dir/player-0.log" -Quiet)){if((Get-Date) -gt $limit){throw 'Falta la plantilla de tres'};Start-Sleep 1}
$area=[Windows.Forms.Screen]::PrimaryScreen.WorkingArea
$w=[int]($area.Width*.52)
$h=[int]($area.Height/2)
foreach($slot in 0..2){
    $clients[$slot].Refresh()
    $handle=$clients[$slot].MainWindowHandle
    $label=if($slot){"Compañero $slot"}else{'TU INVESTIGADOR'}
    [void][TrioWindows]::SetWindowText($handle,"Última Cinta · $label")
    if($slot){[void][TrioWindows]::MoveWindow($handle,$area.Left+$w,$area.Top+($slot-1)*$h,$area.Width-$w,$h,$true)}
    else{[void][TrioWindows]::MoveWindow($handle,$area.Left,$area.Top,$w,$area.Height,$true)}
}
[void][TrioWindows]::SetForegroundWindow($clients[0].MainWindowHandle)
$dir
