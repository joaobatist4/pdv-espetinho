# PDV / Caixa

Rota: `/` · Permissão: `Pdv` · Arquivo principal: `frontend/src/features/pdv/PdvPage.tsx` (1152 linhas)

Tela operacional principal — onde o garçom/caixa abre mesas, monta a comanda e fecha a conta.

## Fluxo completo

1. **Grade de mesas** — cards com ícone por tipo (🍺 balcão / 🪑 mesa), status colorido
   (`Available` / `Occupied` / `BillRequested`), total corrente e tempo decorrido.
   Lista vem de `tablesService.getAll`, com **polling a cada 15s** (`refetchInterval`).
2. **Identificação do funcionário** — ao clicar numa mesa livre, abre um modal que pede a
   **matrícula** (5 caracteres alfanuméricos, gerada automaticamente pelo backend ao
   cadastrar o funcionário — ver `cadastro.md`). Mostra preview do funcionário encontrado
   em tempo real conforme digita. Confirmar chama `setTable(mesaId, null, funcionarioId)`
   no Zustand — a mesa é "aberta" no cliente **sem ainda criar um `Order` no backend**.
   Clicar numa mesa já ocupada (com pedido em aberto) pula direto para o passo 3.
3. **Montagem da comanda** — tela dividida:
   - Esquerda: busca + pílulas de categoria (derivadas dos produtos) + grade de produtos.
   - Direita: comanda dividida em **"ENVIADOS AO PEDIDO"** (itens já persistidos no
     backend, via `ordersService.getById`, também com polling de 15s) e **"A ENVIAR"**
     (carrinho local no Zustand, ainda não enviado).
   - Clicar num produto adiciona ao carrinho local (`addItem` — soma quantidade se o
     produto já estiver no carrinho). É possível anotar uma observação por item (até 100
     caracteres, ex. "sem cebola").
4. **Enviar** — botão muda de rótulo conforme o conteúdo do carrinho local:
   - Tem item com `goesToKitchen = true` → **"🍳 Enviar à Cozinha"**.
   - Só itens diretos (`goesToKitchen = false`, ex. bebidas) → **"➕ Adicionar ao Pedido"**.
   - Ambos os casos chamam a mesma mutation (`sendItems`); a diferença é só visual.
   - Se ainda não existe `Order` para a mesa, ele é criado **nesse momento** (não quando a
     mesa é aberta) — `ordersService.create` seguido de `ordersService.addItems`.
5. **Ajustes pós-envio** — itens já enviados podem ter a quantidade alterada com `+`/`−`
   (`PATCH /orders/{id}/items/{itemId}/quantity`, delta).
6. **Fechar conta** — modal de **pagamento múltiplo** (até 4 linhas), cada uma com método
   (`Cash`/`Pix`/`Debit`/`Credit`/`OnTab`) e valor. Um botão "restante" na última linha
   preenche automaticamente o saldo faltante. Troco é calculado só para linhas em
   dinheiro que excedem o necessário para cobrir o restante. O botão de confirmar só
   habilita quando `|diferença| ≤ 0.005`; o backend também valida essa tolerância
   (`CloseOrderCommandHandler`, margem de `0.01`).
7. **Cancelar pedido** — modal de confirmação separado, destrutivo, avisa que "não gera
   venda" e devolve a mesa para `Livre` (`TableStatus.Available`).
8. **Imprimir a conta** — botão "🖨️ A conta" chama `ordersService.printBill`
   (`POST /orders/{id}/print-bill`), que dispara impressão no `PdvPrintWorker` via
   SignalR — **não é** `window.print()` no navegador (ver `impressao-cozinha.md`).

## Regras de negócio relevantes

- Total mostrado ao caixa = total dos itens já enviados (`table.currentTotal`, vindo do
  servidor) + total do carrinho local ainda não enviado.
- `changeQty` no `cart.store.ts` remove o item do carrinho automaticamente quando a
  quantidade cai a zero ou menos (não gera erro, some da lista).
- O carrinho local (`cart.store.ts`) **não** é persistido — some se a página recarregar.
  O que já foi enviado ao backend (`ordersService.addItems`) sobrevive normalmente.
- Não há atualização em tempo real (SignalR) na tela do PDV — a "vivacidade" da grade de
  mesas e da comanda em aberto vem inteiramente do polling do TanStack Query (15s).

## Backend envolvido

- `OrdersController` (`Create`, `AddItems`, `AdjustItemQuantity`, `Close`, `Cancel`, `PrintBill`).
- `CreateOrderCommandHandler`, `AddOrderItemsCommandHandler`, `CloseOrderCommandHandler`,
  `AdjustOrderItemQuantityCommandHandler`, `CancelOrderCommandHandler`, `PrintBillCommandHandler`.
- `Order` (agregado raiz) — cria itens só através de `Order.AddItems`
  (`OrderItem.Create` é `internal`), garante que só é possível adicionar/fechar/cancelar
  um pedido `Open`.
- Ao adicionar o primeiro item, a mesa muda para `Occupied`; ao fechar, volta para
  `Available` (`AddOrderItemsCommandHandler` / `CloseOrderCommandHandler`).
- Fechar gera uma `Sale` com uma ou mais `SalePayment` (multi-pagamento real no domínio,
  não só na UI).
