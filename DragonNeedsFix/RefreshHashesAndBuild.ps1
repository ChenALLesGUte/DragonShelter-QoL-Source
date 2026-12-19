# Refresh GameContract hashes to match current Managed DLLs, then rebuild.
$ErrorActionPreference = "Stop"
$managed = Join-Path $PSScriptRoot "..\Dragon Shelter\Dragon Shelter_Data\Managed"
$gameContract = Join-Path $PSScriptRoot "DragonShelterDragonNeedsV3\GameContract.cs"
$code = Get-Content $gameContract -Raw

$map = @(
  @{ typeHint = "typeof(Dragon).Assembly.Location"; file = "Assembly-CSharp.dll" },
  @{ typeHint = "typeof(StatManager).Assembly.Location"; file = "GenericServices.dll" },
  @{ typeHint = "typeof(IEntity).Assembly.Location"; file = "Entities.dll" }
)

foreach ($m in $map) {
  $hash = (Get-FileHash -Algorithm SHA256 (Join-Path $managed $m.file)).Hash.ToLowerInvariant()
  $pattern = [regex]::Escape("Check(" + $m.typeHint + ", """) + "[a-f0-9]{64}" + [regex]::Escape(""")")
  $replacement = "Check($($m.typeHint), `"$hash`")"
  $newCode = [regex]::Replace($code, $pattern, $replacement)
  if ($newCode -eq $code) { throw "Failed to update hash for $($m.file)" }
  $code = $newCode
  Write-Host "$($m.file) => $hash"
}

Set-Content -Path $gameContract -Value $code -Encoding UTF8 -NoNewline
dotnet build (Join-Path $PSScriptRoot "DragonNeedsFix.csproj") -c Release
