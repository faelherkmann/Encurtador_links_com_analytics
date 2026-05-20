# Capturas

Esta pasta concentra screenshots usados no README principal e na documentação do
projeto.

## O que capturar (sugestão)

Salve os arquivos como **PNG** com os nomes abaixo. Depois descomente a seção
correspondente no [README raiz](../../README.md).

| Arquivo | O que mostra | Como gerar |
| --- | --- | --- |
| `swagger-overview.png` | Lista completa de endpoints no Swagger UI | Sobe a API, abre `/swagger`, dá zoom out até caber tudo numa tela |
| `register-login.gif` (ou .png) | Fluxo: register → copiar accessToken → Authorize | Captura sequencial do Swagger executando os 3 passos |
| `create-link.png` | `POST /api/links` mostrando o response com `shortUrl` | Dispara `Try it out` no Swagger e printa o "Response body" |
| `qr-code.png` | QR Code gerado via `GET /api/links/{id}/qrcode` | Cola a URL completa do endpoint no navegador (precisa do Bearer no header — use Postman ou extensão) |
| `dashboard-summary.json.png` | Response do `GET /api/dashboard/summary` | Swagger, depois de fazer alguns cliques |
| `top-countries.png` | Response do `GET /api/dashboard/top-countries` | Mostra o feature de geo funcionando (precisa ter clicado uns 3-5x num shortlink local com `SpoofLoopback: true` ativo) |

## Convenções

- **Resolução:** 1280×800 ou maior (legível em laptop)
- **Tema:** escuro ou claro, tanto faz — só seja consistente entre os prints
- **Crop:** corte cabeçalho do navegador, deixa só o conteúdo relevante
- **Sensíveis:** se o access token aparecer, é fim de mundo zero (ele expira em 15min mesmo) — mas se preferir, borre a string com qualquer editor

## Como inserir no README raiz

Depois de adicionar os PNGs aqui, na seção `## Demonstração` do README principal, adicione:

```markdown
![Swagger](docs/screenshots/swagger-overview.png)

### Criando um link curto
![POST /api/links](docs/screenshots/create-link.png)

### QR Code
![QR Code](docs/screenshots/qr-code.png)

### Dashboard
![Top countries](docs/screenshots/top-countries.png)
```
