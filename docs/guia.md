# Guia de desenvolvimento e hospedagem

## O que executar

No desenvolvimento, há dois processos. A API C# escuta na porta 5197. O Vite serve o React na porta 5173 e encaminha `/api` à API. Abra o endereço do Vite para usar a aplicação. Na publicação, um único processo ASP.NET Core serve tudo.

## Ferramentas

Use Git, SDK .NET 8 com ASP.NET Core 8, Node.js 24 LTS com npm e, para a imagem, Docker Engine com o comando `docker`. O destino do projeto é `net8.0`. Um SDK mais recente também pode compilar o projeto, mas é necessário ter o runtime ASP.NET Core 8 para executá-lo. O TypeScript e o Vite são instalados localmente pelo npm. VS Code é opcional.

No Ubuntu 24.04, o SDK pode ser instalado com `sudo apt update` e `sudo apt install dotnet-sdk-8.0 git`. Se já usa nvm, instale o Node com `nvm install 24` e selecione-o com `nvm use 24`. Para instalar Docker, siga as instruções de repositório e pós-instalação correspondentes ao seu Ubuntu. Verifique o daemon com `docker version`. [Instalação do .NET no Ubuntu](https://learn.microsoft.com/dotnet/core/install/linux-ubuntu-install) · [Node.js](https://nodejs.org/en/download) · [Docker Engine](https://docs.docker.com/engine/install/ubuntu/)

No terminal do VS Code, entre na pasta que contém `Dockerfile`, `backend/` e `frontend/`. Neste computador:

```bash
cd /mnt/A41E89C91E899548/Projects/RepyPharma/RepyPharma
git status --short --branch
dotnet --list-sdks
dotnet --list-runtimes
node --version
npm --version
```

## Instalar dependências e compilar

```bash
dotnet restore RepyPharma.sln
npm --prefix frontend ci
dotnet build RepyPharma.sln
npm --prefix frontend run typecheck
npm --prefix frontend run build
```

O build do React também executa a verificação de tipos e escreve em `frontend/dist/`. O arquivo de lock fixa as versões. Para trabalhar apenas no C#, compile com `dotnet build backend/RepyPharma.csproj`. Para trabalhar apenas no React, basta o npm e o contrato TypeScript já versionado.

## Configurar a conexão

O perfil de desenvolvimento usa `ConnectionStrings:LocalConnection`. O destino padrão em `backend/appsettings.Development.json` é o PostgreSQL local em `127.0.0.1:5432`, banco `repypharm`. Neste computador, a conexão completa está nos User Secrets do projeto. Em outra máquina, salve a conexão local autorizada uma vez, a partir da raiz Git. Este comando solicita a string Npgsql completa (host, porta, banco, usuário e senha) e oculta a digitação.

```bash
python3 -c 'import getpass,json; print(json.dumps({"ConnectionStrings:LocalConnection": getpass.getpass("Conexão PostgreSQL local: ")}))' \
  | dotnet user-secrets set --project backend/RepyPharma.csproj
```

Em Production, configure o segredo `AIVEN_DATABASE_URL` no serviço com a URI de conexão fornecida pelo Aiven. Se o serviço guardava essa URI em `ConnectionStrings__DefaultConnection`, `DATABASE_URL` ou `POSTGRES_URL`, copie o valor para `AIVEN_DATABASE_URL` antes da próxima publicação. A API e a fábrica do EF usam a mesma seleção por ambiente. Segredos pertencem apenas ao backend.

## Executar e usar hot reload

**Terminal 1, backend.** Na raiz, execute um dos comandos:

```bash
dotnet run --project backend/RepyPharma.csproj
# Durante a edição de C#, use no lugar do comando acima
dotnet watch --project backend/RepyPharma.csproj run
```

A API fica em `http://localhost:5197`. A documentação interativa fica em `http://localhost:5197/swagger`. O documento JSON fica em `http://localhost:5197/openapi/v1.json`. O perfil local seleciona Development. O backend isolado atende os endpoints, e a SPA precisa da compilação estática ou do Vite.

**Terminal 2, frontend.** Na raiz, execute:

```bash
npm --prefix frontend run dev
```

Abra `http://localhost:5173`. Alterações em TSX e CSS são atualizadas pelo Vite. O menu e as telas privadas dependem de uma sessão válida obtida da API. Com apenas o Vite, é possível editar e compilar o cliente, mas a consulta de sessão mostrará erro se a API estiver desligada. Para trabalhar nos dois lados, mantenha os dois terminais abertos. Use Ctrl+C no terminal correspondente para parar cada processo.

## Tipos da API e testes

Com o backend em Development na porta 5197, execute:

```bash
npm --prefix frontend run api:types
npm --prefix frontend run typecheck
```

Revise a alteração de `frontend/src/api/schema.d.ts` junto com a mudança de DTO ou endpoint. O gerador consulta somente a especificação local.

A partir da raiz, estes comandos executam os testes de regressão e de HTTP sem habilitar a fixture PostgreSQL:

```bash
dotnet build RepyPharma.sln
env -u REPY_RUN_POSTGRES_TESTS -u CONSUMPTION_TEST_CONNECTION dotnet test RepyPharma.sln --no-build
```

Os testes de sessão exercitam o Identity com um provedor em memória. Os testes relacionais legados são informados como ignorados. A fixture relacional cria e remove bancos descartáveis e inclui um teste que aplica migrations. Ela deve permanecer desligada sob as restrições desta migração.

## Gerar uma publicação de produção

No Ubuntu, a partir da raiz:

```bash
npm --prefix frontend ci
npm --prefix frontend run build
dotnet publish backend/RepyPharma.csproj -c Release -o artifacts/publicacao /p:UseAppHost=false
mkdir -p artifacts/publicacao/wwwroot
cp -R frontend/dist/. artifacts/publicacao/wwwroot/
cd artifacts/publicacao
ASPNETCORE_ENVIRONMENT=Production PORT=8080 dotnet RepyPharma.dll
```

A pasta publicada é autônoma em relação ao Node e depende do runtime ASP.NET Core 8. Em produção o acesso do navegador precisa de HTTPS para autenticação e CSRF. A porta HTTP interna é adequada atrás do proxy que termina TLS. Para desenvolvimento local com login por HTTP, use o perfil Development.

## Executar em Docker

A partir da **raiz Git**, informe a conexão local acessível pelo contêiner. Use `host.docker.internal` como host se o PostgreSQL estiver no Ubuntu hospedeiro e aceitar essa origem.

```bash
read -rs -p 'Conexão PostgreSQL local para Docker: ' ConnectionStrings__LocalConnection
echo
export ConnectionStrings__LocalConnection
docker build -t repypharma:local .
docker run --rm -p 127.0.0.1:8080:8080 \
  -e ASPNETCORE_ENVIRONMENT=Development \
  --add-host=host.docker.internal:host-gateway \
  -e ConnectionStrings__LocalConnection repypharma:local
unset ConnectionStrings__LocalConnection
```

Abra `http://localhost:8080`. Development neste comando permite o teste local de cookies via HTTP. O padrão da imagem é Production.

## Publicar no Render futuramente

No Web Service existente, confira o repositório e a branch que estiver autorizada para publicação. Use runtime Docker, contexto na raiz e `./Dockerfile`. Deixe o comando de inicialização a cargo da imagem. Defina `ASPNETCORE_ENVIRONMENT=Production` e confira o segredo `AIVEN_DATABASE_URL` e o HTTPS do Render. O host lê `PORT` e escuta em todas as interfaces. Não configure comando de pré-deploy que aplique migrations ou seed.

Após uma futura publicação autorizada, confira o carregamento de uma rota React direta, a sessão via HTTPS e o retorno 404 de `/api/inexistente`. As chaves de Data Protection assinam cookies e tickets. A substituição do contêiner com chaves efêmeras pode exigir novo login. A persistência dessas chaves depende da infraestrutura disponível no serviço. [Docker no Render](https://render.com/docs/docker) · [Portas e Web Services](https://render.com/docs/web-services)

## Abrir sessões futuras do Codex

Na raiz, escolha o diretório inicial. O CLI lê o contexto da raiz e o contexto específico no caminho de trabalho. O texto entre aspas delimita o escopo da tarefa.

```bash
codex -C frontend "Trabalhe somente no frontend. Use o contrato gerado e preserve os serviços da API."
codex -C backend "Trabalhe somente no backend. Preserve o esquema e os importadores, e descreva qualquer impacto no contrato."
```

A opção `-C` define o diretório de trabalho. Se a alteração depender da outra camada, peça ao agente que identifique a dependência antes de ampliar a tarefa. Para uma tarefa que atravesse as duas camadas, inicie na raiz e consulte os dois AGENTS.md. [Contexto por diretório no Codex](https://developers.openai.com/codex/guides/agents-md/)
