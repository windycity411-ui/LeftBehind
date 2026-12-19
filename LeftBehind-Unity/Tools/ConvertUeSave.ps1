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

# Copy-only safety: read from a temporary copy and never touch the original.
$tempCopy = Join-Path ([IO.Path]::GetTempPath()) ("lb_ue_copy_" + [Guid]::NewGuid().ToString('N') + ".json")
try {
    Copy-Item -LiteralPath $SourceExportJson -Destination $tempCopy -Force
    Write-Output "Read-only copy prepared: $tempCopy"
    Write-Output "Target new Unity slot: $targetPath"
    Write-Output "Run CoreChecks/Unity VerifyU3ToU6.Run or UeSaveImporter.TryConvertWithReport to validate item IDs and write the new slot."
}
finally {
    if (Test-Path -LiteralPath $tempCopy) {
        Remove-Item -LiteralPath $tempCopy -Force
    }
}
