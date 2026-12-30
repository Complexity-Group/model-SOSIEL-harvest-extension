$ErrorActionPreference='Stop'; $ProgressPreference='SilentlyContinue'
$g='https://github.com/LANDIS-II-Foundation'
mkdir stage,dl -Force | Out-Null
Invoke-WebRequest "$g/Core-Model-v8/raw/HEAD/deploy/installer/en-us/LANDIS-II-8.0-setup64.msi" -OutFile dl/core.msi
Invoke-WebRequest "$g/Extension-Biomass-Harvest/raw/HEAD/deploy/installer/LANDIS-II-V8%20Biomass%20Harvest%207.1-setup.exe" -OutFile dl/bh.exe
Start-Process msiexec "/i `"$((Resolve-Path dl/core.msi).Path)`" /qn /norestart" -Wait
$env:Path = [Environment]::GetEnvironmentVariable('Path','Machine') + ';' + $env:Path
Start-Process (Resolve-Path dl/bh.exe).Path '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait
$e='C:\Program Files\LANDIS-II-v8\extensions'
foreach($f in 'Extension.BiomassHarvest-v7','Library.BiomassHarvest-v4','Library.HarvestManagement-v5','Library.SiteHarvest-v3'){ Copy-Item "$e\Landis.$f.dll" src/lib/ -Force }
foreach($f in 'Metadata-v2','Parameters-v2','Succession-v10','UniversalCohorts-v2'){ Invoke-WebRequest "$g/Support-Library-Dlls-v8/raw/HEAD/Landis.Library.$f.dll" -OutFile "src/lib/Landis.Library.$f.dll" }
dotnet build src/sosiel-harvest.csproj -c Debug *> stage/build.txt; if($LASTEXITCODE){ Get-Content stage/build.txt -Tail 30; exit 1 }
Copy-Item "deploy/installer/SHE*" stage/
$iss=(Get-Content "deploy/installer/SHE*.iss" -Raw) -replace '#define BuildDir "[^"]*"','#define BuildDir "..\src\bin\Debug\netstandard2.0"'
Set-Content stage/build.iss $iss -NoNewline
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" "stage\build.iss" *>> stage/build.txt; if($LASTEXITCODE){ Get-Content stage/build.txt -Tail 30; exit 1 }
Get-ChildItem src/lib/*.dll,src/bin/Debug/netstandard2.0/*.dll | ForEach-Object { "$((Get-FileHash $_).Hash.Substring(0,10)) $($_.VersionInfo.FileVersion) $($_.Directory.Name)/$($_.Name)" } | Add-Content stage/build.txt
Get-Content stage/build.txt -Tail 40
