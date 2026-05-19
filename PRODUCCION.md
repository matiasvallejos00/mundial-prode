# 🚀 Guía de Producción — Prode Mundial 2026

## ¿Cómo se guardan usuarios y contraseñas? (IMPORTANTE)

### Las contraseñas NO se guardan en texto plano

Cuando un usuario se registra, la contraseña pasa por este proceso:
```
contraseña_original + "MundialSalt2026" → SHA-256 → hash base64
```
Ejemplo: `"Mundial2026!"` → `"8xK2mN9pL3qR..."` (64 caracteres)

**Lo que se guarda en la base de datos:**
- ✅ Email
- ✅ Username  
- ✅ Hash de la contraseña (irreversible)
- ❌ Jamás la contraseña real

Si alguien roba la base de datos, **no puede recuperar las contraseñas**.

### Para 20-500 usuarios en producción

**Opción 1 — VPS/Servidor propio (recomendado)**

Necesitás:
- Un servidor Linux (Ubuntu 22.04) — DigitalOcean, Linode, Hetzner (~$6-15 USD/mes)
- Un dominio (ej: `prode2026.com`) — ~$10/año
- Docker instalado en el servidor

Pasos:
```bash
# En el servidor
git clone tu-repo (o subir los archivos)
cd Prode

# Configurar variables de entorno (NO poner datos reales en docker-compose.yml)
cp appsettings.json appsettings.Production.json
# Editar appsettings.Production.json con datos reales

# Levantar
docker compose up -d
```

**Opción 2 — Railway / Render (más fácil, gratis para empezar)**

Railway.app permite deployar apps Docker gratis con límites razonables para 20-500 usuarios.

---

## Variables de entorno para producción (NO commitear al repositorio)

Crear un archivo `.env` en la raíz (agregarlo al `.gitignore`):

```env
JWT_KEY=CambiarPorUnaClaveSeguraDe64CaracteresMinimo2026Mundial!
SUPER_USER_EMAIL=tronkyvallejos21@gmail.com
EMAIL_USERNAME=tu-email@gmail.com
EMAIL_PASSWORD=tu-gmail-app-password
MERCADOPAGO_LINK=https://mpago.la/tu-link
APIFOOTBALL_KEY=e504d2fcdb6fb6ffb99af9d8e23acea3
APP_URL=https://tu-dominio.com
```

Y en `docker-compose.yml` para producción:
```yaml
environment:
  - Jwt__Key=${JWT_KEY}
  - ApiFootball__ApiKey=${APIFOOTBALL_KEY}
  - App__Url=${APP_URL}
```

---

## Checklist antes de lanzar

- [ ] Cambiar `Jwt:Key` por una clave de 64+ caracteres aleatoria
- [ ] Configurar SMTP de email real (Gmail App Password o SendGrid)
- [ ] Actualizar `App:Url` con tu dominio real (para los links de email)
- [ ] Configurar HTTPS (usar Nginx + Certbot o Cloudflare)
- [ ] El frontend debe apuntar al dominio real, no a `localhost:5000`

---

## Escala: ¿aguanta 500 usuarios?

**Sí, perfectamente.** SQLite aguanta hasta ~50-100 escrituras simultáneas.
Con 500 usuarios que pronostican antes de cada partido:
- Las escrituras se distribuyen en días/horas antes del partido
- No hay escrituras simultáneas masivas
- Si en algún momento necesitás más, migrar a PostgreSQL es cambiar 2 líneas de código

Para más de 1000 usuarios concurrentes → migrar a PostgreSQL.

