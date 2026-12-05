# Arquitetura e módulos

## Decisões

Um projeto web em .NET 8 mantém a identidade do assembly, o contexto EF e os serviços existentes. A divisão física entre `backend/` e `frontend/` permite desenvolver o cliente e a API separadamente. Em produção o Kestrel atende ambos. O sistema continua usando um único PostgreSQL. Os limites lógicos são suficientes para testar parsers, cálculos e HTTP separadamente.

| Diretório | Responsabilidade |
| --- | --- |
| backend/Api | HTTP, DTOs de sessão e transporte, autorização, CSRF, validação, OpenAPI |
| backend/Domain | Entidades e classificação de tipos de item |
| backend/Models | Projeções, filtros, resultados de análise e memória de cálculo |
| backend/Services/Import | Leitores e validação por formato, consolidação, prévias e confirmação transacional |
| backend/Services/Purchasing | Cálculo, simulação, geração por categoria, revisão, evidências e aprovação de pedidos |
| backend/Services/Implementations e Interfaces | Consultas, cadastros e contratos. O namespace histórico `Implementatios` foi mantido |
| backend/Data e Migrations | Modelo relacional, fábrica, resolução da conexão, migrations e snapshot históricos |
| backend/Infrastructure | Identity e persistência do espelho de estoque. O seeder histórico está sem chamada no host |
| frontend/src | Cliente HTTP, tipos gerados, sessão, rotas, shell e telas provisórias |
| tests | Regressões de domínio, parsers, modelo relacional, autenticação e fronteira HTTP |

## Inventário confirmado

| Módulo navegável | Implementação preservada | Próxima interface ou contrato |
| --- | --- | --- |
| Início | ExecutiveInventory, InventoryCosts, indicadores, composição do valor em estoque e agrupamento por criticidade | Painel executivo |
| Itens em estoque | StockJsonService consulta itens, lotes e saldos do banco. JsonImportService lê o formato legado. PdfParserService e PdfStorageService validam e substituem a posição | Consulta dos itens e interface do upload de PDF |
| Análise de estoque | StockConsumptionQueryService, StockExpiryRiskService, StockTransferQueryService, AbcConsumptionDashboard e XyzCriticalityService | Detalhe por item, ABC, XYZ auditado, validade e transferências |
| Atualização de dados | Consumo diário, preço setorial, entradas mensais, espelho de lotes, prévias e históricos independentes | Seleção de arquivos, prévia, confirmação e histórico em React |
| Pedidos de compras | PurchaseCalculator e PurchaseRequestService mantêm histórico, projeção, evidências do comprador, ajustes, travas por versão e aprovação | Contratos de pedido sem expor PurchaseRequest ou PurchaseLine do EF |
| Notas fiscais | DanfeService, QuotationService e SupplierService mantêm consultas e cadastros reais | Contratos de notas, cotações e fornecedores. Pagamento e solicitação emergencial da tela antiga eram simulações locais |
| Operacional | A página antiga já indicava funcionalidades em preparação | Definir operações com a equipe |
| Configurações | ItemCatalogService e UserSettingsService preservam catálogo, parâmetros, solicitações de senha e perfil | Edição por permissão e administração de senhas |

Os contratos ConsumptionAnalysisService, ConsumptionForecastService, ConsumptionDataQualityService, InventoryAnalysisService, AbcClassificationService, PurchasePlanningService e ConsumptionAggregationService ainda contêm métodos com `NotImplementedException` na referência. O cálculo de compras e o painel ABC concretos têm implementações próprias. Consulte [compras](historico/pedido-de-compras.md), [indicadores](historico/painel-executivo.md) e [contratos analíticos](historico/contratos-servicos-analiticos.md) para as regras especializadas e a evolução histórica.

## Acesso

A sessão vem do ASP.NET Core Identity e das tabelas existentes. A API usa nome ou e-mail, verifica `IsActive`, preserva validação de hash, bloqueio após cinco falhas por 15 minutos e cookie de oito horas com renovação deslizante. As roles existentes são Admin, Farmacia, Almoxarifado e Consulta. Conta ativa sem essas roles pode acessar início e configurações. Mudanças de role e inativação são reavaliadas no servidor.

Leitura de módulos aceita as quatro roles. A importação mensal, a edição do catálogo e a operação de pedidos usam Admin, Farmacia ou Almoxarifado. A edição de XYZ exige Farmacia ou Admin e é conferida no banco pelo serviço. A gestão de solicitações de senha exige Admin. Mantenha essas restrições ao expor serviços adicionais.

**Particularidade do PDF a validar com o responsável.** A tela de atualização restringia o botão aos três perfis de edição. A rota Itens em estoque permitia abrir o mesmo importador às quatro roles, inclusive Consulta. A API de PDF conserva a permissão efetiva desse segundo fluxo. Os CSVs continuam restritos. Uma mudança da regra de PDF exige decisão do responsável.

## Fluxos que exigem confirmação funcional

O protótipo de acompanhamento de pagamento usava data fixa, registros em memória e nenhum serviço de notas. Sua simulação aceitava um PDF/XML até 10 MiB, barrava repetição de número por fornecedor e distinguia nota paga, vencida, com vencimento hoje e a vencer. O formulário demonstrativo exigia valor positivo e recebimento/vencimento a partir da emissão. O cadastro real de DANFE permite valor e quantidade zero e valida vencimento contra recebimento. Os dois fluxos tinham critérios diferentes.

A emergência simulada exigia setor, item, quantidade de 1 a 1.000.000, prazo a partir da referência e justificativa de pelo menos dez caracteres. As prioridades eram moderada, alta e crítica, com estados de aprovação, cotação, envio e conclusão. Esses comportamentos são referência para levantamento futuro. A persistência real de pagamentos, anexos ou solicitações emergenciais exigiria uma especificação própria.

## Persistência

A aplicação mantém `AppDbContext`, `IdentityDbContext`, Npgsql e o esquema anterior. O EF lê a configuração existente de conexão. Credenciais locais devem ser fornecidas por ambiente ou User Secrets. Diretórios de dados e relatórios não integram o build. As validações desta migração não dependem de PostgreSQL operacional. Os detalhes do modelo histórico estão em [banco de dados](historico/banco-de-dados.md).
