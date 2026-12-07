# Autenticação e Autorização

Rota: `/login` (pública) · Sem permissão própria — é pré-requisito para todas as outras.

## Backend

**Fluxo de login** (`Features/Auth/Commands/Login`):
- `AuthController.Login` → `POST /api/auth/login` → `LoginCommandHandler`.
- Busca usuário por e-mail (case-insensitive, e-mail salvo em lowercase — `User.Create`),
  valida senha com `BCrypt.Net-Next`.
- Se ok, gera JWT via `JwtService.GenerateToken` (`backend/src/PdvEspetinho.Api/Services/JwtService.cs`).
- Nunca lança exceção: falha de credencial retorna `Result.Fail`, e o controller responde `401 Unauthorized`.

**Claims do JWT:**
| Claim | Valor |
|---|---|
| `ClaimTypes.NameIdentifier` | `user.Id` (usado em todos os controllers via `CurrentUserId`) |
| `ClaimTypes.Name` | `user.Name` |
| `ClaimTypes.Email` | `user.Email` |
| `role` | `user.Role.ToString()` |
| `permission` | um claim **por permissão** do usuário (`foreach` em `user.Permissions`) |

Expiração configurável via `Jwt:ExpiryHours` (default 12h). Segredo, issuer e audience vêm de `IConfiguration` (`Jwt:Secret`, `Jwt:Issuer`, `Jwt:Audience`).

**Modelo de papéis e permissões** (`PdvEspetinho.Domain.Enums`):

```csharp
enum Role { Admin, Manager, Waiter, Kitchen }

enum Permission { Pdv, Orders, Stock, BeverageStock, Dashboard, Registration, Users }
```

Regra central em `User.HasPermission(Permission)`:
```csharp
public bool HasPermission(Permission permission) =>
    Role == Role.Admin || Permissions.Contains(permission);
```
→ **`Admin` sempre tem acesso a tudo**, independente da lista de `Permissions` gravada.
Para os demais papéis, o acesso é por permissão explícita (não por papel) — o papel serve
hoje só como um preset de conveniência ao criar o usuário (ver `cadastro.md`).

`Permission.BeverageStock` existe no enum mas **não é referenciada em nenhum controller
nem tela** — parece reservada para uma segregação futura de estoque de bebidas que ainda
não foi implementada.

## Frontend

- `LoginPage.tsx` (`frontend/src/features/auth/`) — formulário simples de e-mail/senha, chama `auth.service.ts`.
- `stores/auth.store.ts` — Zustand com middleware `persist` (localStorage, chave `pdv-auth`),
  guarda `user` e `token`. Sobrevive a refresh de página (diferente do carrinho do PDV).
- `hooks/usePermission.ts` — hook de uma linha: `useAuthStore(s => s.hasPermission(permission))`.
- `AppLayout.tsx` usa `hasPermission(...)` para esconder itens de navegação de módulos sem
  permissão (ex.: só mostra o link "Cadastro" se o usuário tiver `Registration`).
- `RequireAuth` em `router.tsx` redireciona para `/login` se não houver `token` no store —
  não há checagem de expiração do JWT no cliente (só quando uma chamada à API retorna 401).

## Seed inicial

Na primeira execução, `DataSeeder` (`Infra.Data/Seed/DataSeeder.cs`) cria:
- Usuário `admin@espetim.com` / `admin123`, papel `Admin`.
- Categorias iniciais do cardápio.

**Trocar a senha do admin após o primeiro login em produção.**
