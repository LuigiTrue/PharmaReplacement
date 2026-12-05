export const modules = [
  { path: '/Estoque/Itens', name: 'Itens em estoque', restricted: true, aliases: ['/Replacement/ReplacementGrid'] },
  { path: '/StockAnalysis', name: 'Análise de estoque', restricted: true, aliases: ['/StockAnalysis/CurvaABC'] },
  { path: '/DataUpdates', name: 'Atualização de dados', restricted: true, aliases: ['/DateUpdates'] },
  { path: '/PedidoCompras', name: 'Pedidos de compras', restricted: true, aliases: [] },
  { path: '/FollowingDanfe/Following', name: 'Notas fiscais', restricted: true, aliases: [] },
  { path: '/Operacional', name: 'Operacional', restricted: true, aliases: [] },
  { path: '/Configuracoes', name: 'Configurações', restricted: false, aliases: ['/User/Settings'] },
]
