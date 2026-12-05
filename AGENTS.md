# RepyPharma

Sistema hospitalar de estoque, consumo, compras e acompanhamento de notas fiscais. A aplicação é um monólito ASP.NET Core com frontend React distribuído na mesma origem. O repositório Git começa neste diretório.

- Em `backend/`, leia o contexto de C#, domínio, importadores, EF Core, PostgreSQL e Identity. Em `frontend/`, leia o contexto de apresentação, navegação e contratos gerados. Os testes da API e dos serviços ficam em `tests/`.
- Preserve as regras observadas no código e nos testes, inclusive precisão decimal, códigos de produto com zeros iniciais e valores indisponíveis. Documente incertezas antes de mudar o significado de um dado.
- Mantenha contas, hashes, roles, modelo relacional e histórico de migrations. Não realize mudanças de banco, seed ou testes contra dados reais para esta migração. Use fixtures sintéticas. Não publique relatórios, segredos, uploads, dumps ou dados do hospital.
- Verifique `git status` antes de editar. Preserve trabalho local. Push, merge e deploy exigem autorização. Atualize o documento do módulo e os testes de regressão quando mudar contratos, regras, comandos ou hospedagem.
- Na raiz, `dotnet build RepyPharma.sln` e `dotnet test RepyPharma.sln` verificam o lado .NET. Use `npm --prefix frontend ci` e `npm --prefix frontend run build` para o cliente. O Dockerfile reúne as duas publicações em um Web Service no Render.
- Comece pelo [guia de uso](docs/guia.md). Consulte [arquitetura e módulos](docs/arquitetura.md), [contratos HTTP](docs/api.md), [importações](docs/importacoes.md) e [relatório da migração](docs/migracao.md) conforme a tarefa. `docs/historico/` reúne fontes de versões anteriores.
