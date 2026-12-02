# Manual e roteiro para gravar a demonstração

## Objetivo e preparação

Grave um vídeo de até **15 minutos** demonstrando a API .NET 8, o frontend React, os papéis de acesso, a persistência, os testes e a documentação DDD. O roteiro abaixo prevê aproximadamente 12 minutos para deixar margem para transições.

### Antes de gravar

1. Instale o .NET 8 SDK e Node.js 20+.
2. Na raiz do projeto, configure o administrador local e inicie a API:

   ```powershell
   $env:Jwt__Key = "dev-only-key-change-me-32-characters-minimum"
   $env:Admin__Email = "admin@fcg.local"
   $env:Admin__Password = "Admin123!"
   dotnet run --project .\src\FCG.Api
   ```

3. Em outro terminal, inicie o frontend:

   ```powershell
   cd .\src\fcg-web
   npm install
   npm run dev
   ```

4. Abra a aplicação em `http://localhost:5173` e o Swagger na URL indicada pelo terminal, acrescida de `/swagger`.
5. Execute `dotnet test` na raiz antes da gravação.
6. Prepare um nome e e-mail inéditos para o usuário comum. Deixe à mão o login administrativo local acima.
7. Feche notificações e aplicativos com informações pessoais. Use apenas dados fictícios e não mostre chaves ou segredos reais.

## Sequência sugerida (12 minutos)

| Tempo | Demonstração | O que narrar / evidência |
|---|---|---|
| 0:00–0:45 | Apresentação | Objetivo do MVP, stack .NET 8 + React hooks, arquitetura monolítica e escopo desta fase. |
| 0:45–1:30 | Estrutura do repositório | Mostrar `src/FCG.Api`, `src/fcg-web`, `tests` e `docs`; mencionar SQLite e migration. |
| 1:30–2:30 | Swagger e persistência | Abrir Swagger; apontar endpoints REST e mencionar aplicação automática de migrations no startup. |
| 2:30–4:00 | Cadastro e validação | Na interface, cadastrar usuário com senha segura; opcionalmente tentar senha curta/fraca e e-mail malformado para mostrar rejeição. |
| 4:00–5:00 | Login e JWT | Autenticar como usuário; mostrar que a biblioteca e aquisição exigem token. Evitar expor token completo na gravação. |
| 5:00–6:30 | Catálogo e biblioteca | Consultar jogos; adquirir um jogo; abrir biblioteca. Tentar adquirir o mesmo jogo novamente e mostrar que a duplicidade é recusada. |
| 6:30–8:00 | Acesso administrativo | Sair e entrar como `admin@fcg.local`; cadastrar um jogo e mostrar o novo item no catálogo. |
| 8:00–9:15 | Usuários e promoções | Mostrar listagem administrativa, alterar papel/status de uma conta e criar promoção com vigência válida. Mostrar o desconto no catálogo. |
| 9:15–10:15 | Autorização | Demonstrar que usuário comum não vê os controles administrativos ou recebe `403` ao tentar endpoint de administrador no Swagger. |
| 10:15–11:15 | Testes, erros e logs | Rodar `dotnet test`; abrir `PromotionSpecs` (BDD Dado/Quando/Então, escrito em TDD) e citar os testes de integração. Mostrar no terminal da API uma linha de log JSON e, no Swagger, uma promoção com datas invertidas retornando `400` em ProblemDetails com `traceId`. |
| 11:15–12:00 | DDD e encerramento | Abrir `docs/event-storming.md`, mostrar fluxos de criação de usuário/jogo, atores, políticas e contextos; citar melhorias futuras. |

## Checklist de cobertura dos requisitos

- [ ] API REST em .NET 8, Swagger e monólito.
- [ ] Cadastro com nome, e-mail validado e senha com mínimo de 8 caracteres, letras, números e caractere especial.
- [ ] Login com JWT e autorização `User` / `Admin`.
- [ ] Jogos, aquisições e biblioteca de usuário.
- [ ] Administração de usuários, cadastro de jogos e criação de promoções.
- [ ] EF Core, SQLite e migration inicial.
- [ ] Middleware de erro/log estruturado e testes unitários.
- [ ] Diagramas/fluxos Event Storming de criação de usuário e jogo.

## Cuidados para a gravação

- Faça um ensaio para garantir que a API está acessível pelo frontend e que o administrador foi criado.
- A base `src\FCG.Api\fcg.db` persiste entre execuções; use registros de demonstração novos ou remova apenas esse arquivo local antes do ensaio caso deseje reiniciar os dados.
- Use a URL HTTP/HTTPS exatamente como exibida pelo terminal. Se a API usar outra porta, configure `VITE_API_URL` e reinicie o Vite.
- Não ultrapasse 15 minutos. Se necessário, encurte a navegação no Swagger, mas mantenha evidência de testes, papéis e Event Storming.
