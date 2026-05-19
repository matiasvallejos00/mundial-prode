# Conectar API-Football al Prode — Guía paso a paso

## ¿Por qué no aparecen los logos ni los horarios reales?

El backend está funcionando bien, pero la API-Football **nunca se llamó todavía**. 
El sistema espera que vos dispares la primera sincronización manualmente.

---

## OPCIÓN A — Desde PowerShell (más fácil)

Con Docker corriendo, abrí PowerShell y ejecutá:

```powershell
# Primero, editá tu contraseña en la línea 13 del script:
notepad SyncAPI.ps1

# Luego ejecutá:
./SyncAPI.ps1
```

---

## OPCIÓN B — Desde el Panel Admin de la web

1. Andá a **http://localhost:3000**
2. Iniciá sesión con tu cuenta de admin
3. Clickeá el tab **⭐ Admin**
4. Clickeá la tarjeta **🌐 API-FOOTBALL** (la que dice `0/100`)
5. Clickeá **🔍 Buscar League ID correcto** (gasta 1 request)
6. Si el ID no es "1", actualizá `appsettings.json`:
   ```json
   "WorldCupLeagueId": "EL_ID_QUE_ENCONTRASTE"
   ```
   Y reiniciá: `docker compose restart backend`
7. Clickeá **🔄 Sync Fixtures Completo** (gasta 1 request)

---

## OPCIÓN C — Desde Swagger

1. Abrí **http://localhost:5000/swagger**
2. Primero autenticate:
   - POST `/api/auth/login` → copiá el `token`
   - Click "Authorize" arriba → pegá `Bearer TU_TOKEN`
3. Ejecutá:
   - GET `api/admin/apifootball/debug-leagues` → buscá el ID del Mundial
   - POST `api/admin/apifootball/sync-fixtures?force=true` → hace el sync

---

## ¿Qué hace el sync?

- Descarga los horarios reales de todos los partidos
- Descarga logos de los 48 selecciones
- Vincula cada partido local con su ID de la API
- Carga resultados de partidos ya terminados
- **Después del primer sync, todo es automático** (el background service lo hace solo)

---

## Presupuesto: cómo NO gastar los 100 requests

| Acción | Requests |
|--------|----------|
| Primer sync completo | 1 |
| Buscar League ID | 1 |
| Sync automático diario (05:00 UTC) | 1/día |
| Por cada partido que termina | 1 |
| Reserva para acciones manuales | ~70-80/día |

**Peor caso día de grupos (8 partidos):** 1 + 8 = 9 requests ✅

