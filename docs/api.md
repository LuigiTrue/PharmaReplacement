# Contratos HTTP

Em Development, abra `/swagger` ou leia `/openapi/v1.json`. O schema é gerado dos controllers e DTOs. O arquivo `frontend/src/api/schema.d.ts` é gerado por `npm --prefix frontend run api:types`. A publicação inclui o frontend compilado, e o prefixo `/api` está reservado para HTTP.

| Método e caminho | Entrada e resultado |
| --- | --- |
| GET /api/auth/csrf | Anônimo ou autenticado. Emite cookie antiforgery e devolve `token` |
| POST /api/auth/login | JSON com `username`, `password`, `rememberMe`. Aceita nome ou e-mail. 204 com cookie ou 401 |
| GET /api/auth/me | 200 com `username`, `name`, `roles`, `canReadModules`. 401 sem sessão |
| POST /api/auth/logout | Sessão autenticada e CSRF. 204 |
| GET /api/estoque/consumo | Quatro roles. Competência corrente de Brasília. `busca`, `filtro` e `pagina` opcional iniciada em 1. Página de 25 por nome e ID |
| GET /api/importacoes/historico | Quatro roles. Histórico mensal dos três relatórios por registro decrescente e ID. `pagina` iniciada em 1, 25 registros |
| POST /api/importacoes/{kind}/previa | Três roles de edição. Multipart com `arquivo` e `competencia` no formato AAAA-MM-01. Retorna prévia, issues e ticket quando confirmável |
| POST /api/importacoes/{kind}/confirmacao | Mesmas roles. JSON com `ticket`. Retorna resultado do serviço, 200 ao concluir ou 422 com issues |
| POST /api/importacoes/{kind}/descarte | Mesmas roles. JSON com `ticket`. Descarta a prévia e retorna 204 |
| POST /api/importacoes/estoque/pdf | Roles da antiga consulta de estoque. Multipart com `arquivo`. 200 com nome e quantidade de itens após gravação |

Use `Consumo`, `Financeiro` ou `Entradas` em `{kind}`. Envie o ticket protegido ao confirmar. O identificador interno do relatório sozinho não autoriza a operação. Permissões e CSRF também são verificados na confirmação.

Em toda escrita, obtenha o token de `/api/auth/csrf` na mesma sessão e envie-o em `X-CSRF-TOKEN`, inclusive no login e logout. O cliente usa URLs relativas e cookies HttpOnly. O cookie exige Secure em produção. Nenhum token de sessão é armazenado em localStorage. A interface de login pode voltar à rota privada originalmente solicitada.

Erros de transporte e de validação usam códigos HTTP e ProblemDetails. A prévia usa `canConfirm` e as issues de negócio do serviço. O status 401 sinaliza sessão ausente ou login recusado, 403 indica perfil sem acesso, 400 indica entrada ou CSRF inválido e 413 indica excesso do limite de transporte. Rotas de API inexistentes retornam 404. Em operações longas propague o CancellationToken até o ponto em que o serviço aceita cancelamento. Para a relação de contratos ainda internos consulte o [inventário](arquitetura.md).
