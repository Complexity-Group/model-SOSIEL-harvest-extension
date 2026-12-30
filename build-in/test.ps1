param($list)
$ProgressPreference='SilentlyContinue'
$g='https://github.com/LANDIS-II-Foundation'; $v='LANDIS-II-V8%20'
$u=@{
 core="$g/Core-Model-v8/raw/HEAD/deploy/installer/en-us/LANDIS-II-8.0-setup64.msi"
 bs711="$g/Extension-Biomass-Succession/raw/HEAD/deploy/past-releases/${v}Biomass%20Succession%207.1.1-setup.exe"
 bsnew="$g/Extension-Biomass-Succession/raw/HEAD/deploy/installer/${v}Biomass%20Succession%207.3.1-setup.exe"
 bh71="$g/Extension-Biomass-Harvest/raw/HEAD/deploy/installer/${v}Biomass%20Harvest%207.1-setup.exe"
}
foreach($x in '40','41'){ $d="$($x[0]).$($x[1])"
 $u["fuel$x"]="$g/Extension-Dynamic-Biomass-Fuels/raw/HEAD/deploy/installer/${v}Dynamic%20Fuel%20System%20$d-setup.exe"
 $u["fire$x"]="$g/Extension-Dynamic-Fire-System/raw/HEAD/deploy/installer/${v}Dynamic%20Fire%20System%20$d-setup.exe"
 $u["out$x"]="$g/Extension-Output-Biomass/raw/HEAD/deploy/installer/${v}Output%20Biomass%20$d-setup.exe" }
mkdir dl,logs -Force | Out-Null
$l='C:\Program Files\LANDIS-II-v8'
function Say($t){ Write-Host $t; Add-Content logs/summary.txt $t }
Invoke-WebRequest $u.core -OutFile dl/core.msi
$p=Start-Process msiexec "/i `"$((Resolve-Path dl/core.msi).Path)`" /qn /norestart" -Wait -PassThru; Say "core: exit $($p.ExitCode)"
$env:Path = [Environment]::GetEnvironmentVariable('Path','Machine') + ';' + $env:Path
foreach($k in $list.Split(',')){
  if($k -eq 'she'){ $f=(Get-ChildItem stage\*-setup.exe).FullName }
  elseif($k -eq 'she300'){ $f=(Get-ChildItem 'deploy\past-releases\*3.0.0-setup.exe').FullName }
  else { Invoke-WebRequest $u[$k] -OutFile "dl/$k.exe"; $f=(Resolve-Path "dl/$k.exe").Path }
  $p=Start-Process $f '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -PassThru
  if(!$p.WaitForExit(90000)){ $p.Kill(); Say "TIMEOUT $k" } else { Say "install ${k}: exit $($p.ExitCode)" }
}
Get-ChildItem "$l\extensions\Landis*.dll","$l\extensions\SOSIEL*.dll" | ForEach-Object { "$((Get-FileHash $_).Hash.Substring(0,10)) $($_.VersionInfo.FileVersion) $($_.Name)" } | Set-Content logs/dlls.txt
& "$l\commands\landis-ii-extensions.cmd" list *> logs/extensions.txt
$procs=@()
foreach($m in 'mode1','mode2','mode1-choiceA','mode1-choiceB'){
  $w="$PWD\run-$m"; Copy-Item tests/Core8.0-SOSIEL3.0 $w -Recurse
  if($m -like 'mode1*'){ Copy-Item build-in/mode1/* $w -Force }
  if($m -like '*choice*'){ Copy-Item build-in/choice/* $w -Force }
  $s=(Get-Content -Raw "$w\scenario_SHE.txt") -replace '>> RandomNumberSeed  1234','RandomNumberSeed  1234'
  if($m -like '*choice*'){ $s=$s -replace '(Duration\s+)200','${1}100' }
  if($m -eq 'mode1-4ha'){ $s=$s -replace 'CellLength\s+100','CellLength 200' }
  Set-Content "$w\scenario_SHE.txt" $s; Say "$m $((Select-String -Path "$w\scenario_SHE.txt" -Pattern '^\s*CellLength').Line)"
  $procs+=,@($m,$w,(Start-Process cmd "/c `"`"$l\commands\landis-ii-8.cmd`" scenario_SHE.txt > console.txt 2>&1`"" -WorkingDirectory $w -PassThru))
}
foreach($x in $procs){ $m,$w,$p=$x
  if(!$p.WaitForExit(600000)){ taskkill /T /F /PID $p.Id | Out-Null; Say "$m TIMEOUT" } else { Say "$m exit $($p.ExitCode)" }
  mkdir "logs/$m" -Force | Out-Null
  Get-ChildItem "$w\*" -Include console.txt,output_SOSIEL*,sosiel-harvest-log.txt,*harvest*log*.csv,spp-biomass-log.csv,Biomass-succession-log.csv | Copy-Item -Destination "logs/$m"
  Get-Content "$w\console.txt" -Tail 8 | ForEach-Object { Say "   $_" }
}

foreach($f in 'output_SOSIEL_Harvest_FM1.csv','spp-biomass-log.csv'){
  $a=(Get-FileHash "logs/mode1-choiceA/$f").Hash; $b=(Get-FileHash "logs/mode1-choiceB/$f").Hash
  Say "same seed twice, $f identical: $($a -eq $b)"
}
Say "SOSIEL library installed: $((Get-FileHash "$l\extensions\SOSIEL-v3.dll").Hash.ToLower())"
