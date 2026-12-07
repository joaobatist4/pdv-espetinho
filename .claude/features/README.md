# Documentação de Funcionalidades — PDV Espetim do Bigode

Este diretório documenta, feature por feature, o que está **realmente implementado** no
sistema (código lido em 2026-07-18). Serve como registro técnico complementar ao
`CLAUDE.md` da raiz do projeto — que traz convenções e stack — enquanto aqui o foco é
**o que cada tela/módulo faz e como**.

## Índice

| Arquivo | Módulo |
|---|---|
| [autenticacao.md](autenticacao.md) | Login, JWT, papéis (`Role`) e permissões (`Permission`) |
| [pdv-caixa.md](pdv-caixa.md) | Tela de caixa (`/`) — abrir mesa, montar comanda, fechar conta |
| [pedidos.md](pedidos.md) | Histórico/relatório de pedidos (`/pedidos`) |
| [impressao-cozinha.md](impressao-cozinha.md) | Impressão automática de comandinha e conta (SignalR + `PdvPrintWorker`) |
| [estoque.md](estoque.md) | Controle de estoque de produtos e insumos (`/estoque`) |
| [cadastro.md](cadastro.md) | Cadastros administrativos (`/cadastro`) — produtos, categorias, insumos, mesas, unidades, usuários, funcionários |
| [dashboard.md](dashboard.md) | Indicadores e gráficos de vendas (`/dashboard`) |

## Nota — arquitetura de impressão/cozinha

Não existe (nem nunca chegou a existir no código, apesar de versões antigas do
`CLAUDE.md` mencionarem) uma tela de Cozinha (KDS) em `/cozinha` no navegador:

- `frontend/src/router.tsx` não tem nenhuma rota `/cozinha`.
- `frontend/src/features/kitchen/` existe mas está **vazia**.
- Não há dependência `@microsoft/signalr` nem uso de `window.print()` no frontend.

O fluxo real é um **serviço Windows separado** (`backend/src/PdvPrintWorker`) que se
conecta ao hub SignalR (`/hubs/kitchen`) e imprime automaticamente em uma impressora
térmica física. Detalhes em [impressao-cozinha.md](impressao-cozinha.md). O `CLAUDE.md`
da raiz já foi atualizado (2026-07-18) para refletir essa arquitetura.
