# ============================================================
#  PRODE MUNDIAL 2026 — Conectar API-Football
#  
#  INSTRUCCIONES:
#  1. Asegurate de que Docker esté corriendo (docker compose up)
#  2. Editá la contraseña en la línea 15
#  3. Ejecutá: ./SyncAPI.ps1
# ============================================================

param(
    [string]$Email    = "tronkyvallejos21@gmail.com",
    [string]$Password = "TU_PASSWORD_AQUI",   # ← CAMBIÁ ESTO
    [string]$Base     = "http://localhost:5000/api"
)

function Invoke-Api($Method, $Path, $Body = $null, $Token = $null) {
    $headers = @{ "Content-Type" = "application/json" }
    if ($Token) { $headers["Authorization"] = "Bearer $Token" }
    $params = @{ Method = $Method; Uri = "$Base$Path"; Headers = $headers; ErrorAction = "Stop" }
    if ($Body) { $params["Body"] = ($Body | ConvertTo-Json -Compress) }
    return Invoke-RestMethod @params
}

Write-Host ""
Write-Host "╔══════════════════════════════════════════╗" -ForegroundColor Yellow
Write-Host "║   PRODE MUNDIAL 2026 — API-Football Sync  ║" -ForegroundColor Yellow
Write-Host "╚══════════════════════════════════════════╝" -ForegroundColor Yellow
Write-Host ""

# ── 1. Login ────────────────────────────────────────────────
Write-Host "[1/4] Iniciando sesión..." -ForegroundColor Cyan
try {
    $login = Invoke-Api "POST" "/auth/login" @{ email = $Email; password = $Password }
    $token = $login.token
    Write-Host "      ✓ Login OK — usuario autenticado" -ForegroundColor Green
} catch {
    Write-Host "      ✗ Error de login: $_" -ForegroundColor Red
    Write-Host "      Verificá email y contraseña" -ForegroundColor Red
    exit 1
}

# ── 2. Verificar presupuesto ────────────────────────────────
Write-Host "[2/4] Verificando presupuesto API..." -ForegroundColor Cyan
$usage = Invoke-Api "GET" "/admin/apifootball/usage" -Token $token
Write-Host "      Requests usados hoy: $($usage.usedToday)/100" -ForegroundColor White
Write-Host "      API habilitada: $($usage.isEnabled)" -ForegroundColor White

if (-not $usage.isEnabled) {
    Write-Host ""
    Write-Host "      ✗ API desactivada. Verificá la API key en appsettings.json" -ForegroundColor Red
    exit 1
}
Write-Host "      ✓ Presupuesto disponible" -ForegroundColor Green
Write-Host ""

# ── 3. Buscar League ID ─────────────────────────────────────
Write-Host "[3/4] Buscando ID del Mundial 2026 en la API (1 request)..." -ForegroundColor Cyan
try {
    $debug = Invoke-Api "GET" "/admin/apifootball/debug-leagues" -Token $token
    Write-Host ""
    Write-Host "      Torneos mundiales encontrados:" -ForegroundColor White
    foreach ($l in $debug.leagues) {
        $seasons = ($l.seasons | ForEach-Object { $_.year }) -join ", "
        Write-Host "      → ID: $($l.id)  |  $($l.name)  |  $($l.country)  |  Temporadas: $seasons" -ForegroundColor Yellow
    }
    Write-Host ""
    
    $wc = $debug.leagues | Where-Object { $_.name -like "*World Cup*" -or $_.name -like "*Mundial*" }
    if ($wc) {
        Write-Host "      ✓ Mundial detectado:" -ForegroundColor Green
        foreach ($w in $wc) {
            Write-Host "        → ID $($w.id): $($w.name)" -ForegroundColor Green
        }
        $correctId = $debug.currentLeagueId
        Write-Host ""
        Write-Host "      ID configurado actualmente: $correctId" -ForegroundColor Cyan
        if ($wc.id -ne $correctId) {
            Write-Host "      ⚠️  El ID puede estar MAL. Actualizá WorldCupLeagueId en appsettings.json" -ForegroundColor Magenta
        }
    }
} catch {
    Write-Host "      ✗ Error: $_" -ForegroundColor Red
}
Write-Host ""

# ── 4. Sync completo ────────────────────────────────────────
$confirm = Read-Host "[4/4] ¿Hacer sync completo ahora? (usa 1 request) [S/N]"
if ($confirm -match "^[sS]") {
    Write-Host ""
    Write-Host "      Descargando fixtures, logos y resultados..." -ForegroundColor Cyan
    try {
        $sync = Invoke-Api "POST" "/admin/apifootball/sync-fixtures?force=true" -Token $token
        Write-Host ""
        if ($sync.success) {
            Write-Host "      ✓ $($sync.message)" -ForegroundColor Green
            if ($sync.changes -and $sync.changes.Count -gt 0) {
                Write-Host "      Cambios:" -ForegroundColor White
                foreach ($c in $sync.changes | Select-Object -First 20) {
                    Write-Host "        • $c" -ForegroundColor Gray
                }
                if ($sync.changes.Count -gt 20) {
                    Write-Host "        ... y $($sync.changes.Count - 20) más" -ForegroundColor Gray
                }
            }
        } else {
            Write-Host "      ✗ Error: $($sync.message)" -ForegroundColor Red
            Write-Host ""
            Write-Host "      SOLUCIÓN: Verificá el WorldCupLeagueId en appsettings.json" -ForegroundColor Magenta
            Write-Host "      Usá el ID del Mundial que aparecio en el paso 3 y reiniciá Docker:" -ForegroundColor Magenta
            Write-Host "      docker compose restart backend" -ForegroundColor White
        }
    } catch {
        Write-Host "      ✗ Error en sync: $_" -ForegroundColor Red
    }
    
    # Verificar resultado final
    Write-Host ""
    $usage2 = Invoke-Api "GET" "/admin/apifootball/usage" -Token $token
    Write-Host "      Requests usados ahora: $($usage2.usedToday)/100" -ForegroundColor White
} else {
    Write-Host "      Sync cancelado." -ForegroundColor Gray
}

Write-Host ""
Write-Host "╔══════════════════════════════════════════╗" -ForegroundColor Yellow
Write-Host "║   Listo. Revisá la app en localhost:3000  ║" -ForegroundColor Yellow
Write-Host "╚══════════════════════════════════════════╝" -ForegroundColor Yellow
Write-Host ""
