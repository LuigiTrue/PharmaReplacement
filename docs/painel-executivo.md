# Painel executivo de estoque

| Token CSS | Tema claro | Tema escuro | Uso |
|---|---|---|---|
| `--app-bg` | #F8FAFC | #09090B | Fundo da página |
| `--app-surface` | #FFFFFF | #121215 | Cabeçalho, cards e grade |
| `--app-surface-muted` | #F1F5F9 | #1B1B20 | Cabeçalhos de coluna, hover e tooltips |
| `--app-border` | #E2E8F0 | #27272A | Divisórias e linhas de grade |
| `--app-text` | #0F172A | #FAFAFA | Texto e números principais |
| `--app-text-muted` | #64748B | #A1A1AA | Eixos, unidades e metadados |
| `--chart-entry` | #3469AE | #76A9FA | Entradas e curva acumulada |
| `--chart-use` | #8374AE | #B8ABED | Consumo |
| `--chart-balance` | #334155 | #D4D4D8 | Saldo observado |
| `--stock-ok` | #047857 | #34D399 | Estoque saudável |
| `--stock-watch` | #92400E | #FBBF24 | Reposição ou excesso |
| `--stock-risk` | #B42336 | #FB7185 | Ruptura |

## Tipografia e gráficos

A página usa Inter quando instalada, seguida de Segoe UI e da fonte do sistema. O título varia de 1,85 a 2,9 rem e os valores principais de 1,35 a 2,25 rem. Títulos de seção têm cerca de 1,15 rem. KPIs, eixos, valores monetários e quantidades usam algarismos tabulares e formatação pt-BR.

Barras agrupadas comparam os fluxos mensais em reais. A linha com pontos representa a posição de estoque. O eixo abrevia milhares e milhões. Foco, toque ou ponteiro revelam os valores completos por competência. Ausências interrompem a série. A curva acumulada assinala os cortes de 80% e 95%. O resumo por categoria agrega as categorias menores em “Demais categorias” quando há mais de cinco.

## Leitura dos indicadores

- **Valor em estoque.** Soma das quantidades do último espelho do mês multiplicadas pelo preço de referência mais recente até aquela competência. Em cada mês o financeiro válido tem preferência sobre as entradas elegíveis ponderadas. A quantidade em mL usa o fator de embalagem cadastrado. A cobertura informa quantos produtos ficaram sem avaliação.
- **Giro mensal.** Consumo líquido confirmado em reais dividido pela média dos saldos valorizados no último dia do mês anterior e do mês selecionado. Exige base positiva, cobertura completa de consumo e preços para as posições observadas.
- **Itens em ruptura.** Contagem dos produtos com saldo observado menor ou igual a zero, após somar os lotes e as unidades do recorte. A ausência de uma linha de saldo tem significado distinto de zero explícito.
- **Acuracidade.** Percentual dos itens fisicamente conferidos cuja quantidade utilizável concorda com o saldo sistêmico. Compras registra o saldo de referência junto da conferência. Para registros anteriores a esse campo, é usada a memória gerada no dia da conferência. A última conferência de cada produto no mês compõe o denominador.
- **Variação.** Diferença em relação ao mês anterior dividida pelo valor anterior, exibida em percentual quando as duas observações são comparáveis e a base é positiva. A minissérie acompanha as competências do filtro.

Os filtros de categoria e competência atingem todo o painel. Para uma unidade específica, o painel exibe a posição observada e sua composição. O diário de consumo e as entradas financeiras são institucionais. A busca, o status e a paginação atuam apenas sobre a grade.

A migration captura o espelho já existente na competência da última atualização de saldo. Cada importação posterior grava a posição consolidada por item e local na mesma transação. Um novo espelho substitui a leitura da mesma competência. O mínimo institucional vem de Compras e o máximo é opcional no cadastro de itens.

## Código

A rota `/Home` monta os componentes Blazor de `Components/Pages/Executive`. As consultas estão em `Services/Implementations/ExecutiveInventory.cs`. O painel usa PostgreSQL, EF Core e gráficos SVG locais. O seletor de tema acompanha a preferência do sistema na primeira visita e mantém a escolha do usuário no navegador.
