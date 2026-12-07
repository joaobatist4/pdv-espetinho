# Pedidos (Histórico / Relatório)

Rota: `/pedidos` · Permissão: `Pedidos` (enum `Permission.Orders`) · Arquivo:
`frontend/src/features/orders/OrdersPage.tsx` (298 linhas)

Tela de consulta histórica de pedidos — não é onde o pedido é operado (isso é o PDV), é
o relatório/auditoria do que já aconteceu (e permite cancelar um pedido ainda aberto).

## Funcionalidade

**Filtros** (aplicados só ao clicar "Filtrar", não a cada tecla):
- Busca livre (mesa, atendente ou produto).
- Status: `Open` / `Closed` / `Cancelled` / todos.
- Data de/até.
- Tamanho de página.

Os filtros ficam em estado local separado do estado "aplicado" usado como chave de query
(`ordersService.getReport`), com `placeholderData` para transição suave entre páginas e
`refetchOnMount: 'always'`.

**Listagem**: tabela paginada (Mesa / Atendente / Status / Abertura / Fechamento / Itens /
Total), com paginação completa (primeira/anterior/próxima/última).

**Modal de detalhe** (clique na linha): itens do pedido com tag `goesToKitchen`
("🍳 Cozinha" / "🏃 Direto" — informativo, não editável aqui), e a divisão de pagamentos
quando o pedido foi fechado (`payLabels`, incluindo `Mixed: '🔀 Misto'` para quando houve
mais de um método). Se o pedido está `Open`, aparece um link "Cancelar este pedido" que
abre uma segunda confirmação e invalida os caches de `orders-report` e `tables`
(reflete imediatamente na grade do PDV).

## Backend envolvido

- `OrdersController.GetReport` → `GetOrdersReportQuery` (QueryStack/Dapper, paginado).
- `OrdersController.GetById` → `GetOpenOrdersQuery.GetByOrderIdAsync`.
- `OrdersController.Cancel` → `CancelOrderCommandHandler` (`Order.Cancel()` — só muda
  status e `ClosedAt`, não gera `Sale`).

## Observações

- Sem atualização em tempo real — refresca só ao aplicar filtro, mudar página, ou
  invalidação manual após cancelar.
- Diferente do PDV, aqui os itens `goesToKitchen = false` também mostram um badge de
  status ("Direto"), mas apenas informativo — o fluxo de avanço de status
  (Aguardando → Preparando → Pronto → Entregue) não está ativo para eles em nenhuma tela
  hoje (ver nota em `impressao-cozinha.md` sobre o KDS não implementado).
