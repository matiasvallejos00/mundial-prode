# ⚽ Prode Mundial 2026

Sistema completo de pronósticos para el Mundial FIFA 2026 (USA · Canadá · México).

## Stack tecnológico

- **Backend:** .NET 8 (ASP.NET Core Web API) + SQLite + Entity Framework Core + JWT Auth
- **Frontend:** React 18 + Vite
- **Deploy:** Docker + Docker Compose

---

## Características

- ✅ Registro e inicio de sesión con JWT
- ✅ **48 equipos** del Mundial 2026 pre-cargados (12 grupos: A-L)
- ✅ Todos los partidos: Fase de Grupos, 32vos, 8vos, 4tos, Semis, 3° Puesto y Final
- ✅ **Múltiples torneos privados** – creá el tuyo y compartí el código con amigos
- ✅ Unirse a torneos con código de invitación de 6 caracteres
- ✅ Sistema de puntos configurable por torneo:
  - Resultado exacto (ej: 3 pts)
  - Ganador/empate/perdedor (ej: 1 pt)
  - Ganador en fase KO (ej: 2 pts)
- ✅ Pronósticos por resultado + ganador en eliminatorias
- ✅ Cálculo automático de puntos al cargar resultados
- ✅ Tabla de posiciones (leaderboard) en tiempo real
- ✅ Interfaz responsive con temática mundialista

---

## Levantarlo con Docker (recomendado)

```bash
git clone <repo>
cd mundial-prode
docker-compose up --build
```

- Frontend: http://localhost:3000
- Backend API: http://localhost:5000
- Swagger: http://localhost:5000/swagger

---

## Desarrollo local

### Backend
```bash
cd backend
dotnet restore
dotnet run
# Corre en http://localhost:5000
```

### Frontend
```bash
cd frontend
npm install
npm run dev
# Corre en http://localhost:3000
```

---

## API Endpoints

| Método | Ruta | Descripción |
|--------|------|-------------|
| POST | /api/auth/register | Registrar usuario |
| POST | /api/auth/login | Iniciar sesión |
| GET | /api/auth/me | Info del usuario (auth) |
| GET | /api/matches | Listar partidos (filtros: stage, group) |
| PUT | /api/matches/{id}/result | Actualizar resultado (auth) |
| GET | /api/teams | Listar equipos |
| GET | /api/tournaments | Mis torneos (auth) |
| POST | /api/tournaments | Crear torneo (auth) |
| POST | /api/tournaments/join | Unirse con código (auth) |
| GET | /api/tournaments/{id}/leaderboard | Ranking del torneo (auth) |
| POST | /api/predictions | Guardar pronóstico (auth) |
| GET | /api/predictions | Mis pronósticos (auth) |

---

## Sistema de puntos

### Fase de Grupos
| Acierto | Puntos por defecto |
|---------|-------------------|
| Resultado exacto (ej: 2-1 y acertás 2-1) | 3 puntos |
| Resultado correcto (acertás quién ganó o si hubo empate) | 1 punto |

### Eliminatorias (R32 → Final)
| Acierto | Puntos por defecto |
|---------|-------------------|
| Ganador correcto | 2 puntos |
| Resultado exacto (bonus adicional) | +3 puntos |

Los puntos son **configurables por torneo** al momento de crearlo.

---

## Flujo de uso

1. **Registrarse / Iniciar sesión**
2. **Crear un torneo** o unirse con el código de un amigo
3. **Seleccionar el torneo** (queda activo en la sesión)
4. **Ir a Partidos**, elegir la fase y cargar pronósticos
5. Ver el **Ranking** en tiempo real

---

## Próximas mejoras sugeridas

- [ ] Notificaciones push cuando empieza un partido
- [ ] Pronósticos del campeón del mundo (puntos extra)
- [ ] Integración con API de resultados en tiempo real
- [ ] Historial de pronósticos por usuario
- [ ] Torneos públicos y buscador
- [ ] Modo administrador para gestionar resultados
- [ ] PWA (instalable como app)

---

Hecho con ❤️ en Argentina 🇦🇷
