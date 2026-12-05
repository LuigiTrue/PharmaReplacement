# Frontend

- React, TypeScript estrito, Vite e React Router. `src/pages/` contém telas, `src/components/` contém o shell, `src/auth/` mantém a sessão e expõe o hook `useSession`. `src/modules.ts` associa os módulos às rotas e aos aliases.
- Centralize HTTP em `src/api/` com URLs relativas, cookies same-origin e token CSRF atual para escrita. Reutilize `schema.d.ts` gerado do OpenAPI. Execute `npm run api:types` com a API local rodando após mudanças de contrato.
- Separe carregamento, sessão anônima, falta de permissão e falha de rede. Use estado local para interações da página e contexto para a sessão. A API decide as permissões. Evite armazenar credenciais ou tokens de sessão no navegador.
- Mantenha cálculos, projeções, interpretação de relatórios, validação de negócio e persistência no backend. As telas provisórias usam apenas autenticação e navegação.
- CSS convencional e substituível. A identidade visual, as bibliotecas de componentes e o Design System serão definidos depois. Preserve rótulos, foco de teclado, legibilidade e comportamento móvel quando o visual mudar.
- Neste diretório use `npm ci`, `npm run dev`, `npm run typecheck` e `npm run build`. Atualize os documentos de rotas e contratos quando mudar o fluxo. Consulte o [guia](../docs/guia.md).
