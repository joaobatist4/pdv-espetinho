# Impressão de Comandinha e Conta (Cozinha)

Sem rota no frontend — é um fluxo **automático em background**, não uma tela.

## Arquitetura atual (importante: difere do `CLAUDE.md` da raiz)

O `CLAUDE.md` descreve uma tela de Cozinha (KDS) pública em `/cozinha` com atualização em
tempo real via SignalR. **Essa tela não existe no código atual** — não há rota `/cozinha`
em `router.tsx`, a pasta `frontend/src/features/kitchen/` está vazia, e não há dependência
`@microsoft/signalr` no frontend.

Em vez disso, o sistema usa uma **impressão automática server-to-service**:

```
PdvPage (garçom envia itens / pede a conta)
        │
        ▼
Backend (PdvEspetinho.Api) ── SignalR Hub "/hubs/kitchen" ──▶ PdvPrintWorker
                                                              (serviço Windows,
                                                               roda perto da impressora
                                                               térmica da cozinha)
```

### Backend — `PdvEspetinho.Api`

- **`KitchenHub`** (`Api/Hubs/KitchenHub.cs`) — hub `[Authorize]` em `/hubs/kitchen`.
  Único método RPC exposto ao cliente: `ReportPrinterStatus(string status)`, usado pelo
  worker para avisar quando a impressora está sem papel/offline/etc (`Clients.All.SendAsync("PrinterAlert", ...)`).
- **`KitchenHubNotifier`** (`Api/Services/KitchenHubNotifier.cs`, implementa
  `IOrderKitchenNotifier`) — dispara dois eventos para todos os clientes conectados ao hub:
  - `NewOrder` (`KitchenPrintDto`) — disparado quando itens são adicionados a um pedido
    (`AddOrderItemsCommandHandler` → evento de domínio `OrderItemsAddedEvent`).
  - `PrintBill` (`BillPrintDto`) — disparado por `PrintBillCommandHandler`
    (`POST /orders/{id}/print-bill`, botão "🖨️ A conta" no PDV).

### `PdvPrintWorker` — serviço Windows separado (`backend/src/PdvPrintWorker`)

Projeto `.csproj` próprio, roda como Windows Service junto à impressora térmica.

- **`SignalRWorkerService`** (`Services/SignalRWorkerService.cs`) — `BackgroundService` que:
  1. Autentica contra a API (`ApiAuthService`, obtém JWT) e conecta ao hub
     (`{ApiUrl}/hubs/kitchen?access_token={token}`), com reconexão automática.
  2. Escuta `NewOrder` → `PrintService.PrintAsync(job)` (imprime comandinha de cozinha).
  3. Escuta `PrintBill` → `PrintService.PrintBillAsync(bill)` (imprime a conta).
  4. A cada 30s, checa o status da impressora física (`PrinterMonitor.GetStatus`) e, se
     não estiver `Ok`, chama `ReportPrinterStatus` de volta para o hub.
  5. Em erro de conexão, invalida o token e tenta reconectar a cada 15s.
- **`ApiAuthService`** — obtém/renova o JWT usado pelo worker para autenticar no hub.
- **`PrintService`** — formata e envia o job para a impressora (via Windows).
- **`PrinterMonitor`** — consulta o status da impressora no SO.

### DTOs de impressão (`PdvEspetinho.Domain/Dtos`)

- `KitchenPrintDto` — comandinha (mesa, itens que vão para a cozinha).
- `BillPrintDto` — conta (mesa, funcionário, itens, valores).

## Status por item (`OrderItemStatus`) — implementado no domínio, não exposto na UI

`Order.UpdateItemStatus` e o enum `OrderItemStatus` (`Pending`/`Preparing`/`Ready`/
`Delivered`) existem e publicam `OrderItemStatusChangedEvent`, mas **nenhum controller
expõe um endpoint para acionar essa transição** hoje (não há `UpdateOrderItemStatus`
command/endpoint no código atual, apesar de uma nota antiga em
`.claude/notes/status-tracking-direto.md` mencionar isso). Também não há mais nenhum
listener de `ItemStatusChanged` no frontend. Ou seja: o rastreamento de status por item
ficou represado no domínio depois que o KDS em navegador foi substituído pela impressão
automática — é candidato a limpeza ou a reativação futura, dependendo do que fizer
sentido para o fluxo da cozinha.

## Resumo do que está realmente ativo hoje

| O quê | Como |
|---|---|
| Comandinha vai para a cozinha | Impressão automática via `PdvPrintWorker`, disparada ao enviar itens no PDV |
| Conta impressa para o cliente | Impressão automática via `PdvPrintWorker`, disparada pelo botão "🖨️ A conta" |
| Tela de cozinha no navegador | **Não existe** |
| Acompanhamento de status por item (preparando/pronto) | **Não exposto** em nenhuma tela |
