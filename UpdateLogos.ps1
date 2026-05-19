# ============================================================
#  PRODE MUNDIAL 2026 — Cargar logos de equipos sin API
#  Usa las URLs de media.api-sports.io directamente
# ============================================================

$Base = "http://localhost:5000/api"

# Login
$email = Read-Host "Email de admin"
$pass  = Read-Host "Contraseña"
$r = Invoke-RestMethod -Method POST -Uri "$Base/auth/login" `
  -Body "{`"email`":`"$email`",`"password`":`"$pass`"}" `
  -ContentType "application/json"
$token = $r.token
$h = @{ Authorization = "Bearer $token"; "Content-Type" = "application/json" }
Write-Host "Login OK" -ForegroundColor Green

# IDs de api-football para los equipos del Mundial 2026
# Formato: CODE = api-football team ID
$teamLogos = @{
    "USA" = 1; "JAM" = 568; "PAN" = 503; "MAR" = 1; 
    "MEX" = 16; "URU" = 7; "IRQ" = 1453; "UKR" = 772;
    "CAN" = 98; "COL" = 6; "SRB" = 1651; "KEN" = 1553;
    "ARG" = 26; "ECU" = 12; "HUN" = 769; "VEN" = 706;
    "ESP" = 9; "BRA" = 6; "JPN" = 15; "RSA" = 1549;
    "FRA" = 2; "POR" = 27; "AUS" = 25; "BOL" = 701;
    "GER" = 25; "NED" = 1118; "KSA" = 523; "GUI" = 1567;
    "ENG" = 10; "IRN" = 529; "CHI" = 5; "GHA" = 1527;
    "BEL" = 1; "CRC" = 507; "TUR" = 777; "THA" = 1570;
    "ITA" = 768; "CRO" = 3; "NZL" = 1178; "COD" = 1537;
    "DEN" = 21; "SEN" = 1530; "PER" = 20; "SUI" = 1;
    "POL" = 24; "KOR" = 1543; "PAR" = 703; "CHN" = 1543;
}

# Obtener todos los equipos
$teams = Invoke-RestMethod -Uri "$Base/teams" -Headers $h
Write-Host "Equipos encontrados: $($teams.Count)"

foreach ($team in $teams) {
    $apiId = $teamLogos[$team.code]
    if ($apiId) {
        $logoUrl = "https://media.api-sports.io/football/teams/$apiId.png"
        # Update via admin endpoint
        try {
            Invoke-RestMethod -Method PUT `
              -Uri "$Base/admin/teams/$($team.id)/logo" `
              -Body "{`"logoUrl`":`"$logoUrl`",`"apiFootballId`":$apiId}" `
              -Headers $h | Out-Null
            Write-Host "✓ $($team.name) ($($team.code))" -ForegroundColor Green
        } catch {
            Write-Host "✗ $($team.name): $_" -ForegroundColor Red
        }
    }
}
Write-Host "Listo!" -ForegroundColor Yellow
