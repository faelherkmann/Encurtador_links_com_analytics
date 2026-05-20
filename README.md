# LinkShortener

> Encurtador de links com autenticação JWT, dashboard de analytics e enrichment geográfico assíncrono. Construído em ASP.NET Core 8 seguindo Clean Architecture.

<!-- Substituir USUARIO/REPO pelo seu user e nome do repo no GitHub -->
[![CI](https://github.com/USUARIO/REPO/actions/workflows/ci.yml/badge.svg)](https://github.com/USUARIO/REPO/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![License](https://img.shields.io/badge/license-MIT-green)

---

## Demonstração

### Visão geral da API no Swagger
![Swagger overview](docs/screenshots/swagger-overview.png)

### Registro e obtenção do token JWT
![Register / Login](docs/screenshots/register-login.png)

### Criando um short link autenticado
![Create link](docs/screenshots/create-link.png)

### QR Code gerado on-demand
![QR Code](docs/screenshots/qr-code.png)

### Dashboard agregado
![Dashboard summary](docs/screenshots/dashboard-summary.png)

### Geo enrichment funcionando (BackgroundService + ip-api)
![Top countries](docs/screenshots/top-countries.png)

> Mais detalhes sobre como as capturas foram tiradas estão em [`docs/screenshots/README.md`](docs/screenshots/README.md).

---

## Features

- **Criação e redirecionamento de links curtos** com short code Base62 de 6 caracteres
- **Autenticação JWT** com access token + refresh token rotacional (BCrypt para senhas)
- **Analytics por clique:** IP, user-agent, timestamp, país (enriquecido em background)
- **Dashboard agregado:** totais, série temporal, top links, distribuição de navegadores, top países
- **QR Code** gerado on-demand para qualquer link (PNG inline)
- **Rate limiting por IP** em endpoints sensíveis (login, redirect)
- **Geo enrichment** desacoplado do request path via `BackgroundService` periódico
- **Provider de geo plugável** — ip-api.com hoje, MaxMind amanhã (uma interface, duas impls)

---

## Arquitetura

Clean Architecture com 5 projetos. Dependências apontam pra dentro (`Domain` é o núcleo, ninguém depende de `Infrastructure`).

```mermaid
graph TB
    Client["Cliente HTTP"] --> API

    subgraph Solution["LinkShortener.sln"]
        direction TB
        API["LinkShortener.API<br/>Controllers, Auth, Rate Limiting, Swagger"]
        App["LinkShortener.Application<br/>LinkService, AuthService, DashboardService<br/>Interfaces, DTOs, Base62, UserAgentClassifier"]
        Domain["LinkShortener.Domain<br/>Link, ClickAnalytics, User, RefreshToken"]
        Infra["LinkShortener.Infrastructure<br/>AppDbContext, BCrypt, JWT, QRCoder, ip-api"]

        API --> App
        App --> Domain
        API --> Infra
        Infra --> App
    end

    Infra --> DB[("SQL Server<br/>LocalDB")]
    Infra -.HTTP.-> IpApi["ip-api.com"]
    Bg["GeoEnrichmentBackgroundService<br/>(periódico, 30s)"] -.-> Infra
    Bg -.-> IpApi
```

---

## Stack

| Camada | Tecnologia |
| --- | --- |
| Runtime | .NET 8 (LTS) |
| Web | ASP.NET Core 8 (Web API + Swagger/OpenAPI) |
| Persistência | Entity Framework Core 8 + SQL Server (LocalDB em dev) |
| Auth | JWT Bearer (HS256) + BCrypt.Net-Next |
| Rate limiting | `Microsoft.AspNetCore.RateLimiting` (built-in) |
| QR Code | QRCoder 1.6 |
| Geo enrichment | ip-api.com via `HttpClient` tipado + `BackgroundService` |
| Testes | xUnit |
| Build | `LinkShortener.sln` (formato clássico) |

---

## Decisões de design

### Por que Clean Architecture?
Separar **regra de negócio** (Application/Domain) de **detalhes técnicos** (Infrastructure/API) deixa o core do projeto **testável sem subir banco** e independente do framework web. Trocar EF Core por Dapper, ou ASP.NET por minimal APIs, mexe em apenas duas camadas.

### Por que `IAppDbContext` em Application?
Padrão do Clean Architecture do Jason Taylor/eShopOnContainers. Application expõe a interface (`DbSet<T>`, `SaveChangesAsync`), Infrastructure provê a impl. Application não conhece o provider SQL — só o **shape** de leitura/escrita.

### Por que JWT com refresh token rotacional?
Access token de 15 min (limita a janela de comprometimento) + refresh token de 7 dias **com rotação**: cada uso do refresh **revoga o anterior** e emite um novo. Se um refresh token vazar e for usado pelo atacante, o usuário legítimo é desconectado e percebe — sinal claro de comprometimento.

### Por que Base62 (não Guid) pro short code?
URLs precisam ser **curtas e bonitas**. `aZ91Kx` cabe em qualquer lugar (QR Code menor, layout mobile). Geração via `RandomNumberGenerator` + retry se colidir + índice único no banco.

### Por que enrichment de geo em background, não no redirect?
Redirect é **hot path** — cada milissegundo conta pra UX. Chamar uma API externa síncrona no `RedirectController` adicionaria latency e dependência da disponibilidade da ip-api.com no critical path.
A solução: `RedirectController` salva o clique com `Country` = null e retorna imediatamente. Um `BackgroundService` periódico (built-in `IHostedService`) pega lotes de cliques não enriquecidos e popula geo de forma assíncrona. Resultado: **redirect rápido e resiliente**, enrichment eventualmente consistente.

### Por que `IGeoLocationService` abstrato?
ip-api.com é grátis mas tem rate limit e é HTTP-only. MaxMind GeoLite2 é offline e profissional mas exige signup + .mmdb de 70 MB. Em vez de casar com uma escolha, abstraí via interface — trocar provedor = registrar outra impl no DI.

### Por que rate limiting com partition por IP?
Ataques de credential stuffing/brute force vêm de muitos IPs simultaneamente, mas cada IP individualmente faz muitas tentativas. Partitionar o limiter por `RemoteIpAddress` permite legítimos compartilharem o servidor sem prejudicar uns aos outros, mas trava atacantes individualmente. Endpoints autenticados (links, dashboard) **não** têm rate limit porque o JWT já reduz a superfície.

### Por que NÃO há Frontend (ainda)?
O foco do portfolio é demonstrar **backend sólido**. Swagger cobre toda a superfície da API e é o que recrutador técnico usa pra avaliar contratos. React/Razor entra na Fase 3b quando fizer sentido.

---

## Estrutura de pastas

```
src/
├── LinkShortener.Domain/             # Entidades puras — zero dependências
│   └── Entities/                     # Link, ClickAnalytics, User, RefreshToken
│
├── LinkShortener.Application/        # Casos de uso, DTOs, interfaces
│   ├── Abstractions/                 # IAppDbContext
│   ├── Auth/                         # IAuthService, AuthService, interfaces JWT/hash
│   ├── Common/                       # Base62Encoder
│   ├── Analytics/                    # UserAgentClassifier
│   ├── Dashboard/                    # IDashboardService, DashboardService
│   ├── DTOs/                         # Request/Response records
│   ├── Geo/                          # IGeoLocationService, GeoInfo
│   ├── Links/                        # ILinkService, LinkService
│   └── Qr/                           # IQrCodeGenerator
│
├── LinkShortener.Infrastructure/     # Detalhes técnicos
│   ├── Auth/                         # BCryptPasswordHasher, JwtTokenService
│   ├── Geo/                          # IpApiGeoLocationService, BackgroundService
│   ├── Persistence/                  # AppDbContext, EF Configurations, Migrations
│   └── Qr/                           # QrCodeGenerator (usa QRCoder)
│
├── LinkShortener.API/                # Adapter HTTP
│   ├── Auth/                         # CurrentUserService
│   ├── Controllers/                  # Auth, Links, Redirect, Dashboard
│   ├── RateLimiting/                 # RateLimitOptions
│   └── Program.cs                    # Composição: DI, middleware, JWT, Swagger
│
└── LinkShortener.Tests/              # xUnit
    ├── Base62EncoderTests.cs
    ├── BCryptPasswordHasherTests.cs
    ├── JwtTokenServiceTests.cs
    └── UserAgentClassifierTests.cs
```

---

## Rodando via Docker (recomendado)

Sobe API + SQL Server em containers, com migrations aplicadas automaticamente. Funciona com **um único comando**.

### Pré-requisitos
- **Docker Desktop** ([download](https://www.docker.com/products/docker-desktop/))

### Passos

```powershell
# 1. Copia o template de variáveis de ambiente
cp .env.example .env

# 2. (opcional) Edita .env e troca o JWT_SECRET / SQL_SA_PASSWORD
#    O default já funciona em dev; só troque pra produção.

# 3. Sobe tudo
docker compose up --build
```

A API fica em `http://localhost:8080`. Swagger em `http://localhost:8080/swagger`. SQL Server exposto em `localhost:14330` (caso queira conectar com SSMS/Azure Data Studio).

Pra parar: `Ctrl+C` no terminal, e `docker compose down` pra remover containers (dados do banco persistem em volume nomeado `sqlserver_data`).

---

## Rodando localmente (sem Docker)

### Pré-requisitos
- **.NET 8 SDK** ([download](https://dotnet.microsoft.com/download/dotnet/8.0))
- **SQL Server LocalDB** (vem com Visual Studio ou SQL Server Express)

### Passos

```powershell
# 1. Restaurar pacotes
dotnet restore

# 2. Configurar o secret JWT (única vez, fica em User Secrets — não vai pro git)
cd src/LinkShortener.API
dotnet user-secrets set "Jwt:Secret" "$(openssl rand -base64 48)"
cd ../..

# 3. Aplicar migrations (cria banco LinkShortenerDb no LocalDB)
dotnet ef database update `
  --project src/LinkShortener.Infrastructure/LinkShortener.Infrastructure.csproj `
  --startup-project src/LinkShortener.API/LinkShortener.API.csproj

# 4. Subir a API
dotnet run --project src/LinkShortener.API/LinkShortener.API.csproj
```

A API sobe em `http://localhost:5113`. Swagger em `http://localhost:5113/swagger`.

### Testes

```powershell
dotnet test
```

---

## Endpoints

### Autenticação (público, rate-limited 5/min/IP)

| Método | Rota | Descrição |
| ------ | ----------------------- | ----------------------------------------- |
| POST   | `/api/auth/register`    | Cria conta. Retorna access + refresh token |
| POST   | `/api/auth/login`       | Login. Retorna access + refresh token |
| POST   | `/api/auth/refresh`     | Troca refresh token por novo par (rotação) |

### Redirect (público, rate-limited 100/min/IP)

| Método | Rota | Descrição |
| ------ | -------- | ------------------------------------- |
| GET    | `/{code}` | Redireciona pra URL original + analytics |

### Links (autenticado, filtrado pelo usuário)

| Método | Rota | Descrição |
| ------ | --------------------------------- | ------------------------------------- |
| POST   | `/api/links`                       | Cria novo short link |
| GET    | `/api/links`                       | Lista links do usuário |
| GET    | `/api/links/{id}/analytics`        | Drill-down: série temporal + browsers do link |
| GET    | `/api/links/{id}/qrcode`           | QR Code PNG do short URL |

### Dashboard (autenticado, agregados por usuário)

| Método | Rota | Descrição |
| ------ | --------------------------------------- | ------------------------------------- |
| GET    | `/api/dashboard/summary`                 | Totais + cliques hoje/7 dias |
| GET    | `/api/dashboard/clicks-per-day?days=30`  | Série temporal contínua (default 30, max 365) |
| GET    | `/api/dashboard/top-links?take=10`       | Top N links por `ClickCount` |
| GET    | `/api/dashboard/browsers`                | Distribuição de navegadores |
| GET    | `/api/dashboard/top-countries?take=10`   | Top N países (ignora cliques sem geo) |

---

## Exemplos de uso

### 1. Criar conta

```http
POST /api/auth/register
Content-Type: application/json

{
  "email": "raphael@example.com",
  "password": "senha12345"
}
```

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "kqOA1pZ...==",
  "refreshTokenExpiresAt": "2026-05-26T19:40:08Z"
}
```

### 2. Criar link curto

```http
POST /api/links
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
Content-Type: application/json

{
  "originalUrl": "https://youtube.com"
}
```

```json
{
  "id": "ddfca920-04dc-4063-9f16-461874165ed5",
  "originalUrl": "https://youtube.com",
  "shortCode": "AbC123",
  "shortUrl": "http://localhost:5113/AbC123",
  "clickCount": 0,
  "createdAt": "2026-05-19T19:40:08Z",
  "expiresAt": null
}
```

### 3. Usar o link e ver analytics

```http
GET /AbC123                              # → 302 redirect pra youtube.com
GET /api/dashboard/summary               # → totais
GET /api/dashboard/top-countries?take=5  # → países que clicaram
```

---

## Roadmap

- [x] **Fase 1 — MVP:** CRUD de links, redirect, analytics básico
- [x] **Fase 2 — Auth JWT:** Users, BCrypt, refresh token rotacional, User Secrets
- [x] **Fase 3 — Dashboard:** summary, série temporal, top links, browsers
- [x] **Fase 4.1 — QR Code:** PNG on-demand via QRCoder
- [x] **Fase 4.2 — Rate Limiting:** Particionado por IP, configurável
- [x] **Fase 4.3 — Geo enrichment:** ip-api.com via BackgroundService assíncrono
- [ ] **Fase 4.4 — Cache Redis:** Read-through em `ResolveAndTrackAsync`
- [x] **Fase 5.1 — README profissional:** diagrama, decisões de design, screenshots
- [x] **Fase 5.2 — Docker & Compose:** `docker compose up` sobe API + SQL Server
- [x] **Fase 5.3 — GitHub Actions:** Build + test em cada push/PR, badge no README
- [ ] **Fase 6 — Deploy:** Azure App Service + Azure SQL

---

## Licença

MIT — veja [LICENSE](LICENSE).

---

## Contato

Construído por **Raphael Herkmann** como projeto de portfólio.

- LinkedIn: <(https://www.linkedin.com/in/raphael-herkmann/)>
- Email: <faelherkmann@gmail.com>
- GitHub: <(https://github.com/faelherkmann)>
