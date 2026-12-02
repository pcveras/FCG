# FIAP Cloud Games (FCG)

MVP monolítico para cadastro de usuários, catálogo e biblioteca de jogos digitais, com API REST em .NET 8 e interface React com hooks. O projeto foi desenvolvido a partir dos requisitos da Fase 1.

## Funcionalidades

- Cadastro e autenticação por e-mail e senha, com senha protegida por hash e token JWT.
- Papéis `User` e `Admin`; somente administradores podem administrar contas, jogos e promoções.
- Catálogo público, aquisição demonstrativa de jogos e biblioteca pessoal.
- Promoções vinculadas a um jogo ou aplicáveis ao catálogo, com período de validade e percentual de desconto.
- Persistência SQLite via Entity Framework Core e migration inicial.
- Regras de negócio nas entidades de domínio (`User`, `Game`, `UserGame`, `Promotion`), com `DomainException` para violações.
- Middlewares próprios: `ErrorHandlingMiddleware` (respostas `application/problem+json` com `traceId`) e `RequestLoggingMiddleware` (log estruturado em JSON de cada requisição, com `X-Correlation-ID`).
- Swagger com autenticação Bearer.
- Testes unitários de domínio, especificações BDD (Dado/Quando/Então) para promoções e biblioteca e testes de integração da API.

## Objetivos

- Entregar a base da plataforma FCG: identidade e acesso, catálogo, biblioteca e promoções.
- Garantir persistência, qualidade (testes, TDD/BDD) e boas práticas (DDD, tratamento de erros, logs estruturados).
- Preparar o monólito para as próximas fases (pagamentos, matchmaking e servidores).

> A aquisição representa a inclusão do jogo na biblioteca para fins de demonstração; esta fase não implementa cobrança.

## Pré-requisitos

- .NET 8 SDK
- Node.js 20 ou superior e npm

## Configuração e execução local (PowerShell)

Na raiz do repositório, configure as variáveis de desenvolvimento e inicie a API:

```powershell
$env:Jwt__Key = "dev-only-key-change-me-32-characters-minimum"
$env:Admin__Email = "admin@fcg.local"
$env:Admin__Password = "Admin123!"
dotnet run --project .\src\FCG.Api
```

O banco `src\FCG.Api\fcg.db` será criado na primeira execução. A migration inicial é aplicada automaticamente. A conta administrativa configurada será criada se ainda não existir. Use essas credenciais apenas em ambiente local; em produção configure valores fortes e secretos fora do repositório.

- API: <http://localhost:5000> ou a URL indicada no terminal
- Swagger: acrescente `/swagger` à URL da API

Em outro terminal, instale e inicie o frontend:

```powershell
cd .\src\fcg-web
npm install
npm run dev
```

Abra <http://localhost:5173>. Se a API estiver em outra URL, defina `VITE_API_URL` antes de iniciar o Vite (por exemplo, `$env:VITE_API_URL = "https://localhost:7001"`).

### Logs estruturados

Os logs do console saem em JSON (configurado em `src/FCG.Api/appsettings.json`), com escopo `CorrelationId` e propriedades como `Method`, `Path`, `StatusCode`, `ElapsedMs` e `UserId`. Para ver em formato texto durante o desenvolvimento:

```powershell
$env:Logging__Console__FormatterName = "simple"
```

## Testes

```powershell
dotnet test
```

| Suíte | O que cobre |
|---|---|
| `Domain/PasswordPolicyTests`, `Domain/EmailPolicyTests` | Senha segura (8+ caracteres, letras, números e especiais) e formato de e-mail |
| `Domain/UserTests`, `Domain/GameTests` | Invariantes de conta, papéis e status; dados e preço do jogo |
| `Domain/PromotionSpecs`, `Domain/LibrarySpecs` | Especificações BDD (Dado/Quando/Então) escritas em ciclo TDD: vigência, faixa de desconto, maior desconto aplicável, preço final e aquisição sem duplicidade |
| `Api/ApiEndpointsTests` | Integração com a API real (`WebApplicationFactory` e SQLite temporário): validação, JWT, `401`/`403`, promoções, biblioteca, ProblemDetails e correlation id |

## Estrutura

```text
FCG.sln
src/
  FCG.Api/
    Domain/      entidades, políticas de e-mail/senha e DomainException
    Data/        AppDbContext (EF Core)
    Migrations/  migration InitialCreate
    Middleware/  tratamento de erros e log de requisições
    Contracts/   requests e responses da API
    Services/    emissão de token JWT
  fcg-web/       React + TypeScript + Vite; autenticação e fluxos da plataforma
tests/
  FCG.Api.Tests/
    Domain/      testes unitários e especificações BDD
    Api/         testes de integração
docs/
  event-storming.md     fluxos e visão DDD da Fase 1
  roteiro-video.md      manual e roteiro para gravar a demonstração (até 15 min)
  relatorio-entrega.txt modelo do relatório de entrega
```

## Documentação da entrega

- [Event Storming e visão DDD](docs/event-storming.md)
- [Manual e roteiro para o vídeo](docs/roteiro-video.md)
- [Modelo do relatório de entrega](docs/relatorio-entrega.txt)
- [Enunciado original da Fase 1](docs/TC%20NETT%20-%20Fase%201.pdf)

O diagrama Event Storming em Mermaid pode ser copiado para Miro ou ferramenta equivalente. A equipe deve preencher `docs/relatorio-entrega.txt` com nome do grupo, integrantes, usernames do Discord, link da documentação, repositório e URL do vídeo.
