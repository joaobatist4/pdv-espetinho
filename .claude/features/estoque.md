# Estoque

Rota: `/estoque` · Permissão: `Estoque` (enum `Permission.Stock`) · Arquivo:
`frontend/src/features/stock/StockPage.tsx` (285 linhas)

Controla dois tipos de itens em abas separadas: **Produtos** (itens vendáveis com
`hasStock = true`) e **Insumos** (matéria-prima usada no preparo, não vendida
diretamente).

## Funcionalidade

- Abas "Produtos" / "Insumos", cada uma com contador total e contador de itens abaixo do
  mínimo (badge vermelho "!").
- Busca por nome (insumos também buscam por fornecedor).
- KPIs no topo diferem por aba: produtos mostram total de itens e quantos estão em
  baixa; insumos somam também o **valor total em estoque a custo**
  (`Σ quantidade × custoPorUnidade`).
- Tabela por item: barra de progresso da quantidade (relativa a `mínimo × 3`, limitada a
  100%), vermelha se `IsBelowMinimum`, verde caso contrário; badge "⚠️ Baixo" / "✅ OK".
- Ações por linha:
  - **`−`** — saída rápida de 1 unidade, direto para a API, sem confirmação.
  - **`+`** — abre modal de **entrada de estoque**: mostra estoque atual, campo de
    quantidade (aceita vírgula/ponto), observação opcional, e preview do "novo estoque".
    Produtos arredondam para inteiro; insumos aceitam decimal.
  - **`📋`** — abre modal de **histórico de movimentações**
    (`GET /stock/{productId}/movements` ou `/supplies/{id}/movements`), com badge por
    tipo (▲ Entrada verde / ▼ Saída vermelho / ↔ Ajuste âmbar) e "antes → depois".

## Observação técnica

Esta é a única tela que chama a API diretamente via `lib/api.ts` em vez de um
`*.service.ts` dedicado — não existe `stock.service.ts` nem `supplies.service.ts` em
`src/services/`.

## Backend envolvido

- `StockController` — `GET /stock`, `POST /stock/adjust`, `GET /supplies`,
  `POST /supplies`, `PUT /supplies/{id}`, `PATCH /supplies/{id}/quantity`,
  `GET /stock/{productId}/movements`, `GET /supplies/{id}/movements`.
- `AdjustStockCommandHandler` / `AdjustSupplyQuantityCommandHandler` — ajustam a
  quantidade e registram um `StockMovement` (`Entry`/`Exit`/`Adjustment`).
- Entidades: `StockItem` (vínculo 1:1 com `Product`, `Quantity` + `MinimumQuantity`,
  `IsBelowMinimum`), `Supply` (insumo com `CategorySlug`, `Unit`, `CostPerUnit`,
  `Quantity`, `MinimumQuantity`, `Supplier`, `IsActive`), `StockMovement`
  (`ProductId` **ou** `SupplyId`, nunca ambos — snapshot de quantidade antes/depois).
