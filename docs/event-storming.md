# Event Storming e visão DDD — FCG Fase 1

## Limite do domínio

Monólito modular de uma plataforma de jogos. O MVP cobre identidade e acesso, catálogo e biblioteca, e promoções. Pagamentos, partidas online e servidores ficam fora do escopo desta fase.

### Atores e políticas

- **Visitante**: consulta catálogo e promoções, registra uma conta e autentica.
- **Usuário**: adquire um jogo para demonstração e consulta a própria biblioteca.
- **Administrador**: gerencia usuários, cadastra jogos e cria promoções.
- Uma conta nova recebe o papel `User`; o papel `Admin` só é concedido pelo processo de bootstrap administrativo ou por outro administrador.
- Uma promoção é válida dentro do intervalo informado e pode valer para um jogo ou para o catálogo.

## Event Storming — criação de usuário e aquisição

```mermaid
flowchart LR
    Visitor[Visitante] -->|preenche nome, email e senha| Register[Comando: Registrar usuário]
    Register --> Policy{Email válido e senha segura?}
    Policy -->|não| Rejected[Cadastro rejeitado com erros de validação]
    Policy -->|sim| Exists{Email já cadastrado?}
    Exists -->|sim| Duplicate[Cadastro rejeitado: email em uso]
    Exists -->|não| UserCreated((Evento: Usuário criado))
    UserCreated --> DefaultRole[Política: papel User e conta ativa]
    UserCreated --> Login[Comando: Autenticar]
    Login --> Credentials{Credenciais válidas e conta ativa?}
    Credentials -->|não| LoginRejected[Autenticação rejeitada]
    Credentials -->|sim| TokenIssued((Evento: Token JWT emitido))
    TokenIssued --> Browse[Comando: Consultar catálogo]
    Browse --> SelectGame[Usuário seleciona jogo disponível]
    SelectGame --> Acquire[Comando: Adquirir jogo]
    Acquire --> AlreadyOwned{Já pertence à biblioteca?}
    AlreadyOwned -->|sim| Conflict[Operação rejeitada: aquisição duplicada]
    AlreadyOwned -->|não| GameAcquired((Evento: Jogo adquirido))
    GameAcquired --> Library[Consulta: Biblioteca do usuário]
```

## Event Storming — catálogo, jogos e promoções

```mermaid
flowchart LR
    Admin[Administrador autenticado] -->|cadastra título, descrição e preço| CreateGame[Comando: Cadastrar jogo]
    CreateGame --> ValidGame{Dados válidos?}
    ValidGame -->|não| InvalidGame[Cadastro rejeitado com erros de validação]
    ValidGame -->|sim| GameCreated((Evento: Jogo cadastrado))
    Admin -->|define desconto e período| CreatePromo[Comando: Criar promoção]
    CreatePromo --> ValidPromo{Desconto e datas válidos?}
    ValidPromo -->|não| InvalidPromo[Promoção rejeitada]
    ValidPromo -->|sim| PromoCreated((Evento: Promoção criada))
    PromoCreated --> Applies[Política: jogo específico ou catálogo]
    Applies --> Active{Dentro do período de vigência?}
    Active -->|sim| Discount[Catálogo apresenta desconto]
    Active -->|não| Regular[Catálogo apresenta preço regular]
```

## Contextos e modelo

| Contexto | Responsabilidade | Entidades principais |
|---|---|---|
| Identidade e acesso | Cadastro, autenticação, papéis e status | `User` |
| Catálogo | Dados dos jogos e consulta do catálogo | `Game` |
| Biblioteca | Relação entre conta e jogos adquiridos | `UserGame` |
| Promoções | Descontos e vigência | `Promotion` |

`UserGame` é a entidade associativa que impede aquisição duplicada pela chave composta (`UserId`, `GameId`). As entidades ficam no mesmo monólito e no mesmo contexto SQLite nesta fase. As regras que atravessam fronteiras são coordenadas pelos endpoints e serviços da aplicação.

### Regras de negócio no domínio

As invariantes ficam nas próprias entidades. Quando uma é violada, o domínio lança `DomainException` com o campo afetado. O `ErrorHandlingMiddleware` converte isso em `400` (`application/problem+json`).

| Regra | Onde |
|---|---|
| E-mail em formato válido, normalizado em minúsculas | `EmailPolicy`, construtor de `User` |
| Senha com 8+ caracteres, letras, números e caractere especial | `PasswordPolicy` |
| Nome entre 2 e 120 caracteres; conta nova é `User` e ativa | `User` |
| Administrador não altera o próprio papel nem desativa a própria conta | `User.ChangeRole`, `User.SetActive` |
| Título obrigatório e preço entre 0 e 100.000 (centavos) | `Game` |
| Prevalece o maior desconto vigente aplicável; preço final arredondado | `Game.BestDiscount`, `Game.PriceWithDiscount` |
| Jogo não pode ser adquirido duas vezes pelo mesmo usuário | `UserGame.Acquire` (e chave composta no banco) |
| Desconto entre 0,01% e 100%; fim posterior ao início; vigência inclusiva | `Promotion` |
| Promoção sem jogo vale para todo o catálogo | `Promotion.AppliesTo` |

## Comandos e consultas da API

| Ação | Endpoint | Acesso |
|---|---|---|
| Registrar / autenticar | `POST /api/auth/register`, `POST /api/auth/login` | Público |
| Listar catálogo / promoções | `GET /api/games`, `GET /api/promotions` | Público |
| Consultar biblioteca / adquirir jogo | `GET /api/library`, `POST /api/library/{gameId}/acquire` | Usuário autenticado |
| Criar / remover jogo | `POST /api/games`, `DELETE /api/games/{id}` | Administrador |
| Administrar contas | `GET /api/users`, `PATCH /api/users/{id}/role`, `PATCH /api/users/{id}/status` | Administrador |
| Criar promoção | `POST /api/promotions` | Administrador |

## Infraestrutura e evolução

- EF Core aplica a migration versionada `InitialCreate` ao iniciar a API.
- SQLite simplifica a execução local do MVP; o modelo pode migrar para outro provedor relacional em fases futuras.
- Senhas são armazenadas com `PasswordHasher`; JWT autentica as rotas protegidas e transporta o papel.
- `RequestLoggingMiddleware` registra cada requisição em log estruturado (JSON) com `CorrelationId`; `ErrorHandlingMiddleware` padroniza erros em ProblemDetails.
- Próximos contextos possíveis: checkout/pagamentos, matchmaking e gerenciamento de servidores, fora desta fase.
