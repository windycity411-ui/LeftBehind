param(
    [Parameter(Mandatory = $true)][string]$SourceExportJson,
    [Parameter(Mandatory = $true)][string]$OutputDirectory,
    [string]$NewSlotName = 'UE_Migrated_Copy'
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $SourceExportJson)) {
    throw "Source export JSON not found: $SourceExportJson"
}

$targetPath = Join-Path $OutputDirectory ("LeftBehind_Unity_Map_" + $NewSlotName + ".json")
if (Test-Path -LiteralPath $targetPath) {
    throw "Refusing to overwrite existing slot file: $targetPath. Choose a new -NewSlotName."
}

$csvPath = Join-Path (Split-Path $PSScriptRoot -Parent) 'Assets\Game\Core\DT_Items.csv'
if (-not (Test-Path -LiteralPath $csvPath)) {
    throw "Item catalog CSV not found: $csvPath"
}

# Load canonical 19 item stack limits from DT_Items.csv.
$limits = @{}
Get-Content -LiteralPath $csvPath | Select-Object -Skip 1 | ForEach-Object {
    if (-not [string]::IsNullOrWhiteSpace($_)) {
        $cols = $_ -split ','
        $limits[$cols[0]] = [int]$cols[-3]
    }
}

$knownFields = @(
    'Version', 'MapName', 'HomeWay', 'Day', 'Hour', 'Weather',
    'Hunger', 'Energy', 'Warmth', 'Inventory', 'HomeLocker',
    'Skills', 'CropPlots', 'Flags', 'ConsumedActors', 'IndoorRemaining', 'UnmappedFields'
)

# Copy-only safety: read from a temporary copy and never touch the original.
$tempCopy = Join-Path ([IO.Path]::GetTempPath()) ("lb_ue_copy_" + [Guid]::NewGuid().ToString('N') + ".json")
$tempOut = $targetPath + ".tmp"

try {
    Copy-Item -LiteralPath $SourceExportJson -Destination $tempCopy -Force
    $raw = Get-Content -LiteralPath $tempCopy -Raw -Encoding UTF8
    $src = $raw | ConvertFrom-Json

    # Detect unmapped top-level fields (never silently dropped).
    $unmapped = New-Object System.Collections.Generic.List[string]
    foreach ($prop in $src.PSObject.Properties) {
        if ($knownFields -notcontains $prop.Name) {
            $unmapped.Add($prop.Name)
        }
    }
    if ($src.UnmappedFields) {
        foreach ($f in $src.UnmappedFields) {
            if (-not [string]::IsNullOrEmpty($f) -and -not $unmapped.Contains($f)) {
                $unmapped.Add($f)
            }
        }
    }

    # Validate bag (12) and locker (24) item IDs & stack limits.
    $unknownItems = New-Object System.Collections.Generic.List[string]
    $bag = @()
    if ($src.Inventory) { $bag = @($src.Inventory) }
    $locker = @()
    if ($src.HomeLocker) { $locker = @($src.HomeLocker) }

    if ($bag.Count -gt 12) { throw "Bag overflow: $($bag.Count) > 12" }
    if ($locker.Count -gt 24) { throw "HomeLocker overflow: $($locker.Count) > 24" }

    foreach ($row in $bag) {
        if (-not $limits.ContainsKey($row.itemId)) { $unknownItems.Add("Bag:$($row.itemId)") }
        elseif ($row.count -le 0 -or $row.count -gt $limits[$row.itemId]) { throw "Invalid Bag stack: $($row.itemId) x$($row.count)" }
    }
    foreach ($row in $locker) {
        if (-not $limits.ContainsKey($row.itemId)) { $unknownItems.Add("HomeLocker:$($row.itemId)") }
        elseif ($row.count -le 0 -or $row.count -gt $limits[$row.itemId]) { throw "Invalid HomeLocker stack: $($row.itemId) x$($row.count)" }
    }

    if ($unknownItems.Count -gt 0) {
        throw ("Unknown item IDs rejected: " + ($unknownItems -join ', '))
    }

    $clamp = { param($v, $min, $max) if ($v -lt $min) { $min } elseif ($v -gt $max) { $max } else { $v } }
    $day = if ($src.Day -and $src.Day -ge 1) { [int]$src.Day } else { 1 }
    $hour = if ($null -ne $src.Hour) { [float]$src.Hour } else { 8.0 }
    $weather = if ($null -ne $src.Weather -and $src.Weather -ge 0 -and $src.Weather -le 3) { [int]$src.Weather } else { 0 }

    $v2 = [ordered]@{
        version         = 2
        mapName         = $NewSlotName
        homeWay         = if ($null -ne $src.HomeWay) { [int]$src.HomeWay } else { 0 }
        player          = [ordered]@{ position = [ordered]@{ x = 0; y = 1; z = 0 }; yawDegrees = 0; pitchDegrees = 0 }
        clock           = [ordered]@{
            day     = $day
            hour    = $hour
            weather = $weather
            flags   = @($src.Flags | Where-Object { -not [string]::IsNullOrEmpty($_) })
        }
        survival        = [ordered]@{
            hunger = & $clamp $(if ($null -ne $src.Hunger) { [float]$src.Hunger } else { 85.0 }) 0 100
            energy = & $clamp $(if ($null -ne $src.Energy) { [float]$src.Energy } else { 90.0 }) 0 100
            warmth = & $clamp $(if ($null -ne $src.Warmth) { [float]$src.Warmth } else { 100.0 }) 0 100
        }
        inventory       = [ordered]@{
            bag    = $bag
            locker = $locker
        }
        skills          = if ($src.Skills) { @($src.Skills) } else { @() }
        cropPlots       = if ($src.CropPlots) { @($src.CropPlots) } else { @() }
        generators      = @()
        indoorStock     = if ($src.IndoorRemaining) { @($src.IndoorRemaining) } else { @() }
        pickupRemaining = @()
        builtStructures = @()
        consumedActors  = @($src.ConsumedActors | Where-Object { -not [string]::IsNullOrEmpty($_) })
    }

    if (-not (Test-Path -LiteralPath $OutputDirectory)) {
        New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
    }

    $jsonOut = $v2 | ConvertTo-Json -Depth 8
    [IO.File]::WriteAllText($tempOut, $jsonOut, (New-Object Text.UTF8Encoding($false)))
    Move-Item -LiteralPath $tempOut -Destination $targetPath

    $report = [ordered]@{
        status         = 'CONVERTED'
        targetSlotPath = $targetPath
        bagCount       = $bag.Count
        lockerCount    = $locker.Count
        skillsCount    = $v2.skills.Count
        cropPlotsCount = $v2.cropPlots.Count
        indoorStock    = $v2.indoorStock.Count
        flagsCount     = $v2.clock.flags.Count
        consumedCount  = $v2.consumedActors.Count
        unmappedFields = @($unmapped)
    }
    Write-Output ($report | ConvertTo-Json -Compress)
}
finally {
    if (Test-Path -LiteralPath $tempCopy) { Remove-Item -LiteralPath $tempCopy -Force }
    if (Test-Path -LiteralPath $tempOut) { Remove-Item -LiteralPath $tempOut -Force }
}
