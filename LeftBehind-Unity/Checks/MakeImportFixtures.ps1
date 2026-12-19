$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root ImportChecks
New-Item -ItemType Directory -Path $out | Out-Null
foreach ($n in 0..2) {
    $inputFile = Join-Path $out "input$n.json"
    $src = @{Version=2; Skills=@(); CropPlots=@(); IndoorRemaining=@()}
    for ($i=0; $i -lt $n; $i++) {
        $src.Skills += @{skillId=@('Farming','Welding')[$i]}
        $src.CropPlots += @{stableId="plot$i"}
        $src.IndoorRemaining += @{supplyId="room$i"; remaining=$i+1}
    }
    $src | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $inputFile -Encoding utf8
    & "$root/Tools/ConvertUeSave.ps1" $inputFile $out "case$n" | Out-Null
    $data = Get-Content "$out/LeftBehind_Unity_Map_case$n.json" -Raw | ConvertFrom-Json
    foreach ($key in 'skills','cropPlots','indoorStock') {
        if ($data.$key -isnot [array] -or $data.$key.Count -ne $n) { throw "Bad array $key for $n" }
    }
}
'Import JSON 0/1/2 PASS'
