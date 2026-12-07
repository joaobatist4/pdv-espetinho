# Cadastro

Rota: `/cadastro` · Permissão: `Cadastro` (enum `Permission.Registration`) · Arquivo:
`frontend/src/features/cadastro/CadastroPage.tsx` (2849 linhas — a maior tela do frontend)

Tela administrativa única que agrupa 7 abas de CRUD, cada uma um componente próprio
dentro do mesmo arquivo. A permissão `Registration` controla o acesso à rota inteira
(`AppLayout`); **não há permissão granular por aba** — quem entra em `/cadastro` vê e
edita todas as 7 abas.

## Abas

### Produtos (`ProductsTab`)
Cardápio vendável. Tabela: nome + subcategoria, categoria (badge), preço, unidade,
"vai para cozinha" (✅/—), "controla estoque" (✅/—), ativo.
Formulário: nome, categoria (`Select` populado por `GET /categories`), subcategoria
(texto livre), preço, unidade (`Select` fixo — ver `UNIT_OPTIONS`), checkboxes
**"🍳 Vai para a cozinha"** (`goesToKitchen`) e **"📦 Controla estoque"** (`hasStock`) —
essas duas flags são a base de várias regras de negócio no PDV/Estoque (ver
`pdv-caixa.md` e `impressao-cozinha.md`). Salvar via `POST/PUT /products`; ativar/inativar
via `PATCH /products/{id}/toggle` (nunca deleta).

### Insumos (`SuppliesTab`)
Matéria-prima. Tabela: nome, categoria (de `/supply-categories`, com fallback para uma
lista fixa `SUPPLY_CATS` se a API não retornar nada), estoque atual (alerta "⚠️ baixo"
se `≤ mínimo`), mínimo, custo/unidade, fornecedor. Formulário equivalente. **Sem
toggle/inativação** — só criar/editar. Salva via `POST/PUT /supplies`.

### Mesas (`TablesTab`)
Checkbox "Mostrar mesas inativas" filtra via `GET /tables?includeInactive=`. Grade de
cards com label, tipo (🍽️ Balcão / 🪑 Mesa, enum `TableType`), e o **status ao vivo**
da mesa (`Available`/`Occupied`/`BillRequested`, refletindo pedidos em andamento — não
editável aqui). Formulário: número, identificação/label, tipo. Salva via
`POST/PUT /tables`; toggle via `PATCH /tables/{id}/toggle` — invalida o cache `tables`
usado também pelo PDV, então mudanças aqui refletem lá.

### Categorias (`CategoriesTab`)
Pill-toggle interno entre **Categorias de Produto** (`/categories`) e **Categorias de
Insumo** (`/supply-categories`) — estruturalmente idênticas. Tabela: ícone, nome, slug
(mono), ordem. Formulário: seletor de emoji (`IconPicker`, paleta fixa `ICON_OPTIONS`),
nome, **slug gerado automaticamente** a partir do nome (`toSlug()`) e só regenerado
enquanto não é edição de um registro existente, ordem de exibição. Salvar categoria de
produto também invalida a lista de produtos; salvar categoria de insumo invalida a lista
de insumos.

### Unidades (`UnitsTab`)
`/units`. Tabela: sigla, descrição, ordem. Formulário simples (sigla, descrição, ordem).
Sem toggle — só criar/editar.

### Usuários (`UsersTab`)
`/users`. Tabela: usuário (avatar com inicial colorida por papel), papel (badge),
permissões (chips ou "Sem acesso"), ativo. Formulário: nome, e-mail, senha (obrigatória
na criação; na edição fica em branco = mantém a senha atual). Botões de **preset por
papel** (Admin/Manager/Waiter/Kitchen) aplicam um conjunto padrão de permissões
(`ROLE_PERMISSIONS`), mas o checklist manual das 7 permissões abaixo pode ser ajustado
livremente depois — o que vale é o que estiver marcado em `form.permissions`, não o
papel em si (lembrando que `Role.Admin` já ignora essa lista em tempo de execução, ver
`autenticacao.md`). Salva via `POST/PUT /users`; toggle via `PATCH /users/{id}/toggle`.

### Funcionários (`EmployeesTab`)
`/employees`. Lista simples com badge de matrícula, nome, ativo/inativo. Formulário tem
**só o campo nome** — a matrícula de 5 caracteres alfanuméricos é gerada
automaticamente pelo backend (`Employee.GenerateMatricula()`), não é editável na criação.
Usada depois no PDV para identificar quem está atendendo a mesa (ver `pdv-caixa.md`).
Toggle via `PATCH /employees/{id}/toggle`.

## Serviços usados

Só **Produtos** e **Funcionários** têm `*.service.ts` dedicado
(`products.service.ts`, `employees.service.ts`); as outras 5 abas chamam a instância
`api` (`src/lib/api.ts`) diretamente com o path cru — não há
`categories.service.ts`, `units.service.ts`, `tables.service.ts` (exceto o de leitura
usado no PDV) nem `users.service.ts`.
