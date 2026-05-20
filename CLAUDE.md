# LinkShortener — Contexto para Claude Code

Encurtador de links com analytics. Projeto de portfólio. Stack: ASP.NET Core 8,
EF Core, SQL Server (LocalDB em dev), JWT (Fase 2), xUnit. Arquitetura: Clean
Architecture em 5 projetos.

## Estado atual (Fases 1, 2, 3, 4.1, 4.2, 4.3, 5.1, 5.2 e 5.3 concluídas)

- Solution `LinkShortener.sln` (formato clássico, abre no Visual Studio) com 5 projetos em `src/`:
  - `LinkShortener.Domain` — entidades puras (`Link`, `ClickAnalytics`, `User`, `RefreshToken`)
  - `LinkShortener.Application` — `IAppDbContext`, DTOs, `Base62Encoder`, `LinkService`, `AuthService`, `DashboardService`, `UserAgentClassifier`, interfaces de auth
  - `LinkShortener.Infrastructure` — `AppDbContext`, EF configurations, `BCryptPasswordHasher`, `JwtTokenService`, DI
  - `LinkShortener.API` — Controllers, `CurrentUserService`, `Program.cs`, Swagger (com botão Authorize)
  - `LinkShortener.Tests` — xUnit (21 testes: Base62, BCrypt, JWT, UserAgentClassifier)
- Migrations aplicadas no LocalDB: `InitialCreate`, `AddUsersAndAuth`, `AddCountryCodeToClickAnalytics`
- Endpoints:
  - **Público:** `POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/refresh`, `GET /{code}` (redirect)
  - **Autenticado (`[Authorize]`):**
    - `POST /api/links`, `GET /api/links` (filtrado pelo `UserId` do token)
    - `GET /api/links/{id}/analytics` — drill-down: stats + série temporal + browsers do link
    - `GET /api/dashboard/summary` — totais e cliques (hoje, 7 dias)
    - `GET /api/dashboard/clicks-per-day?days=30` — série temporal (max 365)
    - `GET /api/dashboard/top-links?take=10` — top N por `ClickCount`
    - `GET /api/dashboard/browsers` — distribuição por navegador
    - `GET /api/dashboard/top-countries?take=10` — top N países (ignora cliques sem geo)
    - `GET /api/links/{id}/qrcode?pixelsPerModule=20` — retorna PNG do short URL

## Decisões já tomadas (não revisitar sem motivo forte)

- **Short code:** Base62 de 6 caracteres via `RandomNumberGenerator`, retry até 5x
  se colidir. `ShortCode` tem índice único no banco.
- **PKs `Guid`** em todas as entidades.
- **`IAppDbContext`** vive em `Application` e expõe `DbSet<T>` — `Application`
  depende de `Microsoft.EntityFrameworkCore` (apenas o pacote core, não o
  provider). É o padrão do Clean Architecture do Jason Taylor / eShopOnContainers.
- **Connection string** em `appsettings.json` apontando pra LocalDB
  (`(localdb)\MSSQLLocalDB`). Não é segredo, fica versionado.
- **HTTPS redirect** ativo apenas fora de dev.
- **Autenticação JWT (Fase 2):**
  - HS256, access token de 15 min, refresh token de 7 dias com **rotação**
    (cada refresh revoga o anterior e gera novo)
  - Senha hasheada com **BCrypt.Net-Next** (factor padrão)
  - `Jwt:Secret` em **User Secrets** (não vai pro git). Issuer/Audience/lifetimes
    em `appsettings.json`. `JwtTokenService` valida que o secret tem ≥32 chars
    no construtor — falha fast se não foi configurado
  - `Link.UserId` continua nullable no schema (links antigos sobrevivem), mas
    `LinkService.CreateAsync` sempre popula a partir do `ICurrentUserService`
  - `RedirectController` permanece **anônimo** — redirect é público por design
  - `[Authorize]` no `LinksController`; `LinkService.ListAsync` filtra por
    `UserId` do usuário logado
- **Docker (Fase 5.2):**
  - `Dockerfile` multi-stage (SDK 8 build → aspnet 8 runtime). User não-root (`app`)
  - `docker-compose.yml` sobe API + SQL Server 2022. Redis comentado pronto
    pra Fase 4.4. SQL exposto em `localhost:14330` (não 1433, evita conflito)
  - **Migrations aplicadas no startup** via flag `Database:AutoMigrate=true`
    no compose (default `false` em `appsettings.json`). UX `docker compose up`
    just-works
  - `.env` com `JWT_SECRET` e `SQL_SA_PASSWORD` — gitignored; template em
    `.env.example`
  - `Geo:SpoofLocalIps` (renomeado de `SpoofLoopback`) reconhece IPs RFC1918
    também — necessário porque dentro do compose o cliente vem como `172.x`
- **Geo enrichment (Fase 4.3):**
  - Provider configurável em `appsettings.json` → `Geo:Provider` (`ipapi` ou
    `none`). Abstraído via `IGeoLocationService`. Migrar pra MaxMind = trocar
    impl + DI
  - **ip-api.com** via `IpApiGeoLocationService` (HttpClient tipado, timeout 2s).
    Free, HTTP-only, ~45 req/min do mesmo IP chamador
  - **Enrichment async via `GeoEnrichmentBackgroundService`** (`BackgroundService`
    nativo): a cada 30s pega até 10 cliques onde `Country IS NULL`, faz lookup,
    grava. Cutoff de 24h pra desistência (parametrizável). Redirect **não tem
    latency adicional** — só salva IP, geo vem depois
  - **Spoof loopback em dev:** `Geo:SpoofLoopback: true` faz `::1`/`127.0.0.1`
    serem consultados como `8.8.8.8` (parametrizável). Permite testar feature
    localmente sem deploy. Em prod, deixar `false`
  - `ClickAnalytics.CountryCode` (ISO-2) adicionado pra renderizar bandeirinhas
    no frontend futuro
- **QR Code (Fase 4.1):**
  - Lib `QRCoder` 1.6.0 (em Infrastructure). Abstraído via `IQrCodeGenerator`
  - `LinkService.GenerateQrCodePngAsync` valida ownership antes de gerar (404
    se não for dono), depois delega pro `IQrCodeGenerator`
  - QR encoda o **short URL** (não a `OriginalUrl`) — analytics continuam funcionando
  - Query param `pixelsPerModule` (clamp 1..50, default 20)
- **Rate Limiting (Fase 4.2):**
  - ASP.NET Core 8 `AddRateLimiter` built-in, **sem nova dependência**
  - Particionado por IP (`Connection.RemoteIpAddress`)
  - Duas policies, configuráveis em `appsettings.json` → `RateLimits:Auth` e
    `RateLimits:Redirect`:
    - `auth` (default 5/min) → `[EnableRateLimiting("auth")]` em `AuthController`
    - `redirect` (default 100/min) → no `RedirectController.RedirectToOriginal`
  - Status 429 + header `Retry-After`. Endpoints autenticados (links, dashboard)
    não têm rate limit por enquanto — JWT já reduz a superfície de abuso
- **Dashboard (Fase 3):**
  - **Sem geo enrichment** — `ClickAnalytics.Country`/`City` continuam nullable e
    não populados. Decisão consciente: MaxMind GeoLite2 adiciona 70MB de DB e
    signup, fica pra Fase 4 (opcional)
  - **UA classification** via `UserAgentClassifier` (manual string-match para
    Chrome/Edge/Firefox/Safari/Opera/Outro — sem nova dependência)
  - **Sem cache** — queries diretas ao SQL com GROUP BY. Cache Redis na Fase 4
    conforme spec
  - `DashboardService` exige usuário autenticado (`RequireUser()` joga 401),
    todas as queries filtram por `Link.UserId == currentUserId`
  - Janelas de tempo: `days` query param, `Math.Clamp(days, 1, 365)`. Retorno
    sempre preenche dias sem clique com `0` (gráfico fica contínuo)

## Roadmap

### Fase 3b (opcional) — Frontend de dashboard
- Decisão adiada: React + Recharts/Chart.js, ou Razor Pages, ou nada (Swagger basta)
- Endpoints backend já existem e estão prontos pra consumo

### Fase 4 — Diferenciais (parcial)
- ✅ **4.1 QR Code** — feito
- ✅ **4.2 Rate limiting** — feito
- ✅ **4.3 Geo enrichment** — feito (ip-api.com + BackgroundService)
- ⏳ **4.4 Cache Redis** — read-through em `LinkService.ResolveAndTrackAsync`
  via `IDistributedCache` + `StackExchange.Redis`. Infra via Docker Compose
  (alinha com Fase 7)

### Fase 5 — Portfolio polish (em andamento)
- ✅ **5.1 README profissional** — diagrama Mermaid, decisões de design,
  endpoints, exemplos, roadmap, LICENSE (MIT), 6 screenshots em
  `docs/screenshots/`
- ✅ **5.2 Dockerfile + docker-compose** — multi-stage build da API +
  SQL Server 2022 (Redis comentado pronto pra 4.4)
- ✅ **5.3 GitHub Actions** — `.github/workflows/ci.yml`: build + test em push/PR
  pra `main`. Badge no README com placeholder `USUARIO/REPO` (Raphael troca
  quando criar o repo)

### Fase 6 — Deploy
- Azure App Service + Azure SQL
- Application Insights

## Convenções

- **Português** em commits, comentários e mensagens de erro de usuário.
  **Inglês** em nomes de classes, métodos, namespaces.
- Rodar `dotnet build` após mudanças estruturais.
- Migrations com nomes descritivos (`AddUsersAndAuth`, não `Migration2`).
- Não introduzir bibliotecas novas sem justificar.
- Comentários: só quando explicam *por quê*, não *o quê*.
- Estrutura: `/Domain/Entities`, `/Application/{Common,DTOs,Abstractions,Links,...}`,
  `/Infrastructure/Persistence`, `/API/Controllers`.

## Comandos úteis

```powershell
# Build & test
dotnet build LinkShortener.sln
dotnet test src/LinkShortener.Tests/LinkShortener.Tests.csproj

# Rodar a API
dotnet run --project src/LinkShortener.API/LinkShortener.API.csproj

# Migrations
dotnet ef migrations add <Nome> `
  --project src/LinkShortener.Infrastructure/LinkShortener.Infrastructure.csproj `
  --startup-project src/LinkShortener.API/LinkShortener.API.csproj `
  --output-dir Persistence/Migrations

dotnet ef database update `
  --project src/LinkShortener.Infrastructure/LinkShortener.Infrastructure.csproj `
  --startup-project src/LinkShortener.API/LinkShortener.API.csproj
```

## Como começar nova sessão

> "Leia o CLAUDE.md. Pendências: Fase 4.4 (Redis) ou Fase 6 (Deploy Azure).
> Mostre o plano antes de editar."
