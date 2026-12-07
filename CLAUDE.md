# PDV Espetim do Bigode — Guia para o Claude

## Contexto do projeto

PDV (ponto de venda) para espetinharia. Repositório único com `backend/` e `frontend/`. Aplicação real em uso operacional — estabilidade e clareza têm prioridade sobre experimentação.

**Regra principal: perguntar antes de qualquer alteração não solicitada explicitamente.**

---

## Backend — `backend/src/`

### Stack
- .NET 10, ASP.NET Core (controllers convencionais, não Minimal API)
- PostgreSQL + EF Core + Npgsql
- MediatR 14, FluentResults 4, FluentValidation 12, BCrypt.Net-Next

### Estrutura de projetos

| Projeto | Responsabilidade |
|---|---|
| `PdvEspetinho.Domain` | Entidades ricas, enums, interfaces de repositório, eventos de domínio. Zero dependências externas. |
| `PdvEspetinho.Infra.Data` | EF Core, mappings, repositórios, migrations, seed |
| `PdvEspetinho.Infra.Services` | Serviços externos (email via MailKit, etc.) |
| `PdvEspetinho.Application` | Handlers MediatR organizados por feature. Nunca lança exceções — retorna `Result<T>`. |
| `PdvEspetinho.QueryStack` | Consultas de tela com Dapper + Npgsql direto. DTOs de leitura. |
| `PdvEspetinho.Api` | Controllers, JWT, SignalR hub, middleware de erro |
| `PdvPrintWorker` | Serviço Windows separado (não é ASP.NET) que roda junto à impressora térmica da cozinha; conecta no hub SignalR do Api e imprime comandinha/conta automaticamente |

### Convenções

**Banco de dados:**
- Entidades em C#: `PascalCase`
- Tabelas e colunas no banco: `snake_case` — mapeados manualmente em cada `IEntityTypeConfiguration`, não via convenção global

**Camada Application:**
- Nunca lançar exceções — retornar `Result.Fail(...)` ou `Result.Ok(...)`
- Cada handler faz uma única operação
- Se o controller precisar de múltiplas operações, ele orquestra os handlers
- Validações via `FluentValidation` no pipeline do MediatR (`ValidationBehavior`)
- Organização por feature: `Features/{Modulo}/Commands/{Operacao}/`

**Camada QueryStack:**
- Usa Dapper com Npgsql direto (SQLKata foi descartado — API v4 incompatível)
- Apenas leitura — nunca escreve no banco
- Cada query é uma classe com método `ExecuteAsync`

**Domain:**
- Modelagem rica — entidades são responsáveis pelas suas próprias operações
- `OrderItem.Create(...)` é `internal` — só `Order.AddItems(...)` cria itens
- Eventos de domínio publicados dentro das entidades, limpos pelo repositório após salvar

**Api:**
- Controllers retornam `BadRequest` quando `result.IsFailed`, `Ok` quando `result.IsSuccess`
- JWT com claims: `userId`, `role`, `permission` (um claim por permissão)
- SignalR hub em `/hubs/kitchen` — não é consumido por nenhuma tela do frontend. É usado
  exclusivamente pelo `PdvPrintWorker` (serviço Windows separado, `backend/src/PdvPrintWorker`)
  para impressão automática: eventos `NewOrder` (comandinha da cozinha) e `PrintBill`
  (conta do cliente) vão do Api → worker; `ReportPrinterStatus`/`PrinterAlert` vão do
  worker → Api para avisar sobre problemas na impressora térmica. Ver
  `.claude/features/impressao-cozinha.md`.

---

## Frontend — `frontend/`

### Stack
- React 19 + TypeScript 5 + Vite 6
- TanStack Query v5 (= React Query renomeado) para server state
- Zustand v5 para client state (auth e carrinho PDV)
- Tailwind CSS v4 via `@tailwindcss/vite`
- `recharts` está no `package.json` mas não é usado em nenhuma tela — o gráfico do
  Dashboard é feito com barras CSS puras
- Sem `@microsoft/signalr` no frontend — não há tela de cozinha em tempo real (ver seção
  "Funcionalidades implementadas")

### Estrutura

```
src/
  features/         # Uma pasta por módulo de negócio
  hooks/            # Hooks reutilizáveis
  lib/              # api.ts, queryClient.ts, utils.ts
  services/         # Funções de chamada à API por domínio
  stores/           # Zustand: auth.store.ts, cart.store.ts
  types/            # Tipos TypeScript espelhando os DTOs do backend
```

### Convenções

- Variáveis de ambiente via `import.meta.env.VITE_*`
- Em dev, Vite faz proxy de `/api` e `/hubs` para `VITE_API_URL`
- Apenas `.env.example` vai pro git — `.env` está no `.gitignore`
- Não há impressão via `window.print()` no navegador. A impressão da comandinha e da
  conta é automática, feita pelo `PdvPrintWorker` (ver seção de Backend)

---

## Funcionalidades implementadas

| Módulo | Rota | Permissão |
|---|---|---|
| Login | `/login` | — |
| PDV / Caixa | `/` | `Pdv` |
| Pedidos | `/pedidos` | `Pedidos` |
| Estoque | `/estoque` | `Estoque` |
| Cadastro | `/cadastro` | `Cadastro` |
| Dashboard | `/dashboard` | `Dashboard` |

Não existe tela de Cozinha (KDS) no navegador — não há rota `/cozinha`. Documentação
completa de cada módulo, feature por feature, em `.claude/features/`.

**Fluxo PDV:**
1. Seleciona mesa → identifica o funcionário atendendo → monta a comanda
2. Adiciona itens ao carrinho local → envia (`AddOrderItems`, cria o `Order` no backend
   se ainda não existir)
3. Comandinha é impressa automaticamente na cozinha via `PdvPrintWorker` (SignalR),
   não via navegador
4. Fecha conta com multi-pagamento (`CloseOrder`) → cria `Sale` + `SalePayment`

**Impressão (cozinha e conta):**
- Sem tela de acompanhamento em tempo real no navegador
- `PdvPrintWorker` (serviço Windows) conecta no hub `/hubs/kitchen` e imprime
  automaticamente: `NewOrder` (comandinha) e `PrintBill` (conta, botão "🖨️ A conta" no PDV)
- Detalhes em `.claude/features/impressao-cozinha.md`

---

## Comandos úteis

```bash
# Backend
dotnet build backend/PdvEspetinho.sln
dotnet run --project backend/src/PdvEspetinho.Api

# Migrations
dotnet ef migrations add <Nome> -p backend/src/PdvEspetinho.Infra.Data -s backend/src/PdvEspetinho.Api
dotnet ef database update -p backend/src/PdvEspetinho.Infra.Data -s backend/src/PdvEspetinho.Api

# Frontend
cd frontend
npm run dev
npm run build
```

## Seed inicial

Na primeira execução da API, o `DataSeeder` cria automaticamente:
- Usuário admin: `admin@espetim.com` / `admin123`
- Categorias do cardápio

**Trocar a senha do admin após o primeiro login.**

---

## Docker e observabilidade

Dois `docker-compose.yml` independentes, ligados pela mesma rede Docker externa
`pdv-network` (criar uma vez com `docker network create pdv-network`, em qualquer ordem):

- **`docker-compose.yml`** (raiz) — sobe a aplicação: `postgres`, `api` (Dockerfile em
  `backend/src/PdvEspetinho.Api/Dockerfile`) e `web` (frontend buildado e servido por
  nginx, com proxy reverso de `/api` e `/hubs` para o container `api` — ver
  `frontend/nginx.conf`). Configuração em `.env` (copiar de `.env.example`).
- **`monitoramento/docker-compose.yml`** — Grafana + Prometheus + Jaeger. Documentação
  completa em `monitoramento/README.md`.

A API expõe:
- `GET /metrics` — métricas Prometheus (`OpenTelemetry.Exporter.Prometheus.AspNetCore`).
- Traces via OTLP/gRPC para `Otel:Endpoint` (`appsettings.json`) — aponta para
  `http://jaeger:4317` em container, `http://localhost:4317` em dev local
  (`appsettings.Development.json`).

Nenhuma das duas stacks depende da outra estar no ar para subir — a API só loga falha ao
exportar traces se o Jaeger não estiver acessível, sem travar requisições.

`PdvPrintWorker` **não** é containerizado — é um serviço Windows que precisa rodar junto
à impressora térmica física, fora do Docker.
