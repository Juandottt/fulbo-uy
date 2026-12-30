# FulboUY

**Estado:** MVP implementado y desplegado en Azure para un piloto; todavía sin usuarios reales

API REST + interfaz React para organizar partidos de fútbol amateur en Uruguay.
Permite registrar jugadores, crear partidos, dividir costos y generar equipos equilibrados automáticamente.

---

## Features

| Feature | Estado |
|---------|--------|
| Autenticación JWT (registro/login) | ✅ Implementado |
| Partidos (crear, listar, ver, unirse) | ✅ Implementado |
| Organizador por partido (cualquier usuario registrado) | ✅ Implementado |
| Perfiles de jugador (velocidad, técnica, pase, defensa) | ✅ Implementado |
| Balanceo de equipos por suma de niveles, con la diferencia a la vista | ✅ Implementado |
| Cambios manuales entre equipos, con la diferencia recalculada | ✅ Implementado |
| División de costos de cancha | ✅ Implementado |
| Confirmación de pagos (el organizador puede deshacer un error) | ✅ Backend y UI implementados |
| Product CRUD / US15 | ✅ Backend implementado |
| Links de invitación (invitados sin cuenta, solo con su nombre) | ✅ Implementado |
| Nivel de cada jugador, puesto por el organizador | ✅ Implementado |
| Quitar a un jugador antes del partido (libera su lugar) | ✅ Implementado |
| Roles Admin/Jugador | ✅ Implementado |
| Frontend React (páginas principales) | ✅ Implementado; falta probarlo en un celular real |
| Admin Management | ❌ No iniciado |
| Deploy del piloto en Azure, en planes gratuitos | ✅ Desplegado (ver [docs/21-azure-deployment.md](docs/21-azure-deployment.md)) |
| Tests unitarios backend | ✅ 83 tests pasando |
| Aviso de privacidad con aceptación, y límite de intentos de ingreso | ✅ Implementado; todavía sin desplegar |
| Auditoría de seguridad ([docs/24-security-audit.md](docs/24-security-audit.md)) | ✅ Hecha, con sus correcciones; todavía sin desplegar |
| Tests end-to-end (Playwright) | ✅ 21 tests pasando sobre el mismo paquete que se despliega, dos en tamaño de celular con control automático de accesibilidad |
| Tests de la API (permisos, invitaciones, pagos, privacidad, límites y arranque) | ✅ 125 tests pasando |

---

## Tech Stack

| Capa | Tecnologías |
|------|-------------|
| **Backend** | C#, .NET 10, ASP.NET Core Web API |
| **Frontend** | React 19, JavaScript, TailwindCSS, Vite |
| **Base de datos** | SQL Server (EF Core, migraciones) |
| **Autenticación** | JWT Bearer tokens, BCrypt |
| **DevOps** | GitHub Actions (CI), Azure App Service y Azure SQL, Docker Compose (uso local) |
| **Documentación** | Swagger / OpenAPI |

---

## Quickstart

### Manual

```bash
# Backend (.NET)
cd src/FulboUY.API
dotnet restore
dotnet run
# API disponible en http://localhost:5089

# Frontend
cd client
npm ci
npm run dev
# UI disponible en http://localhost:5173
```

Requisitos: .NET 10 SDK, una versión de Node compatible con `package-lock.json`, y SQL Server. El SDK está fijado en `global.json`.

Before `dotnet run`, configure the connection string and the JWT secret outside the repository (user-secrets): see [docs/13-local-configuration.md](docs/13-local-configuration.md). Without them the API does not start.

### Docker Compose

```bash
cp .env.example .env
# Completar DB_PASSWORD y JWT_SECRET en .env
docker compose up -d --build
# UI en http://localhost:5173, API en http://localhost:5089
```

Levanta SQL Server, aplica las migraciones y después arranca la API y la UI. Los datos quedan en un volumen de Docker. Es para uso local: no configura HTTPS ni es un deploy.

---

## Estructura del Código

```
fulbouy/
├── src/                         # Backend .NET 10
│   ├── FulboUY.API/             # Controllers, DTOs, configuración HTTP
│   │   └── Controllers/         # Auth, Match, Invitation, PlayerProfile y Product
│   ├── FulboUY.Application/     # Servicios (lógica de negocio), interfaces
│   │   └── Services/            # Casos de uso y reglas de negocio
│   ├── FulboUY.Domain/          # Entidades del dominio (sin dependencias externas)
│   │   └── Entities/            # User, Match, PlayerProfile, InviteLink, Product, etc.
│   └── FulboUY.Infrastructure/  # Repositorios, DbContext, migraciones EF Core
├── tests/                       # Tests unitarios de Application y tests HTTP de la API
├── client/                      # Frontend React + Vite
│   └── src/
│       ├── api/                 # Llamadas HTTP (axios) al backend
│       ├── context/             # AuthContext — estado global del usuario
│       ├── components/          # Navbar, PrivateRoute
│       └── pages/               # LoginPage, MatchesPage, ProfilePage, etc.
├── docs/                        # Estado, historias, roadmap, API y estrategia de tests
├── HANDOFF.md
├── global.json
├── FulboUY.sln
└── docker-compose.yml
```

**Arquitectura:** Clean Architecture en 4 capas (API → Application → Domain ← Infrastructure)

---

## Endpoints Principales

| Método | Endpoint | Descripción | Auth |
|--------|----------|-------------|------|
| POST | `/api/auth/register` | Registrar usuario | No |
| POST | `/api/auth/login` | Login → JWT | No |
| GET | `/api/matches` | Listar los partidos que podés ver | Sí |
| POST | `/api/matches` | Crear partido (quedás como organizador) | Sí |
| POST | `/api/matches/{id}/join` | Unirse a partido | Quien ya puede ver el partido |
| POST | `/api/matches/{id}/invite-link` | Crear o recuperar el link de invitación | Organizador o Admin |
| GET | `/api/invitations/{token}` | Ver el partido de una invitación | No (token del link) |
| POST | `/api/invitations/{token}/guests` | Anotarse como invitado | No (token del link) |
| PUT | `/api/matches/{id}/participants/{participantId}/level` | Poner el nivel de un jugador | Organizador o Admin |
| DELETE | `/api/matches/{id}/participants/{participantId}` | Quitar a un jugador antes del partido | Organizador o Admin |
| POST | `/api/matches/{id}/balance-teams` | Generar equipos | Organizador o Admin |
| POST | `/api/matches/{id}/teams/swap` | Intercambiar dos jugadores entre equipos | Organizador o Admin |
| POST | `/api/matches/{id}/participants/{participantId}/pay` | Confirmar un pago | Organizador o Admin |
| DELETE | `/api/matches/{id}/participants/{participantId}/pay` | Deshacer un pago confirmado por error | Organizador o Admin |
| GET | `/api/players/me` | Mi perfil | Sí |
| PUT | `/api/players/{id}` | Actualizar perfil propio | Sí |
| POST | `/api/products` | Crear producto | Admin |
| GET | `/api/products` | Listar productos activos | Sí |
| GET | `/api/products/{id}` | Obtener producto | Sí |
| PUT | `/api/products/{id}` | Actualizar producto | Admin |
| DELETE | `/api/products/{id}` | Desactivar producto | Admin |

---

## Aprendizajes Clave

1. **Clean Architecture en .NET** — El backend separa HTTP, casos de uso, dominio y persistencia.
2. **JWT y roles** — La API aplica autenticación stateless y autorización Admin/Jugador.
3. **TDD en Application** — Product CRUD fue desarrollado comenzando por tests de servicio.
4. **EF Core Code First** — Los cambios de persistencia se versionan mediante migraciones.

---

## Problemas Conocidos / Pendiente

- [ ] Definir si un producto inactivo debe devolver `404` por ID para usuarios no Admin
- [ ] Agregar tests de API para Product y perfiles
- [ ] Implementar Admin Management
- [x] Deploy del piloto en Azure, en planes gratuitos ([resultado](docs/21-azure-deployment.md))
- [ ] Probar en teléfonos reales
- [ ] Desplegar el aviso de privacidad y los límites, y resolver las consultas legales, antes de invitar a otros grupos ([revisión](docs/22-security-privacy-review.md))

## Documentación

- [Project overview](docs/00_PROJECT_OVERVIEW.md)
- [User stories](docs/05_USER_STORIES.md)
- [Roadmap](docs/11-roadmap.md)
- [API specification](docs/08_API_SPEC.md)
- [Test strategy](docs/09_TEST_STRATEGY.md)
- [Deployment](docs/15-deployment.md)
- [Beta plan](docs/16-beta-plan.md)
- [Frontend redesign](docs/17-frontend-redesign.md)
- [Azure procedure](docs/18-azure-procedure.md)
- [Beta onboarding](docs/19-beta-onboarding.md)
- [Release checklist](docs/20-release-checklist.md)
- [Azure deployment](docs/21-azure-deployment.md)
- [Security and privacy review](docs/22-security-privacy-review.md)
- Históricos, de julio de 2026: [handoff](HANDOFF.md) y [roadmap anterior](docs/06_ROADMAP.md)

---

## Contacto

**Juan Constantin** — Junior Full-Stack Developer | ORT Uruguay  
📧 juanconstantinb@gmail.com  
💼 Disponibilidad: Part-time 4-6 hs/día
