# Dashboard

Rota: `/dashboard` · Permissão: `Dashboard` · Arquivo:
`frontend/src/features/dashboard/DashboardPage.tsx` (152 linhas)

Indicadores de venda para o dono/gerente acompanhar o negócio.

## Funcionalidade

- Seletor de período: **Hoje / 7 dias / 30 dias**, dispara `dashboardService.get(period)`
  (`GET /dashboard?period=...`). Sem polling — só recarrega ao trocar o período.
- 4 KPIs: Faturamento (+ ticket médio), Pedidos Fechados, Em Aberto Agora (com contagem
  de mesas abertas), Estoque Baixo.
- Gráfico de faturamento dos últimos 14 dias, feito com barras CSS puras (sem lib de
  gráfico) — clicar numa barra seleciona o dia e destaca o painel "Top Produtos"
  correspondente.
- Ranking de métodos de pagamento com barra de percentual, ordenado do maior para o menor.

## Backend — `GetDashboardQuery` (Dapper, QueryStack)

Uma única query agregando várias métricas por período:
- `Revenue` / `OrderCount` / `AvgTicket` — soma de `sales.total_amount` no intervalo.
- `OpenRevenue` — soma de itens de pedidos com `status = 'Open'`.
- `OpenTableCount` — contagem de `orders` com `status = 'Aberto'`.
- `LowStockCount` — `stock_items` com `quantity <= minimum_quantity`.
- `TopProducts` — top 10 produtos por quantidade vendida no período.
- `PaymentBreakdown` — total e percentual por `PaymentMethod`.
- `DailyChart` — série dos últimos 14 dias (faturamento + nº de vendas por dia).
