import { useState } from 'react'
import { NavLink, Navigate, Outlet, useLocation } from 'react-router-dom'
import { ApiError, logout } from '../api/client'
import { useSession } from '../auth/SessionProvider'
import { modules } from '../modules'

export function Shell() {
  const { user, refresh } = useSession()
  const location = useLocation()
  const [expanded, setExpanded] = useState(() => window.matchMedia('(min-width: 48rem)').matches)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  if (!user) return <Navigate replace to="/Login" state={{ from: location.pathname + location.search }} />
  async function leave() {
    setBusy(true)
    setError('')
    try { await logout(); await refresh() }
    catch (e) {
      if (e instanceof ApiError && e.status === 401) await refresh()
      else setError('Não foi possível sair. Tente novamente.')
    } finally { setBusy(false) }
  }
  function closeOnMobile() {
    if (!window.matchMedia('(min-width: 48rem)').matches) setExpanded(false)
  }
  return <div className="shell">
    <header><button aria-controls="modules" aria-expanded={expanded} onClick={() => setExpanded(!expanded)}>Menu</button>
      <strong>RepyPharma</strong><span className="identity">{user.name}</span>
      <button onClick={leave} disabled={busy}>Sair</button></header>
    <div className="workspace">
      <nav id="modules" aria-label="Navegação principal" hidden={!expanded} onClick={closeOnMobile}>
        <NavLink to="/Home">Início</NavLink>
        {modules.filter(m => !m.restricted || user.canReadModules).map(m => <NavLink key={m.path} to={m.path}>{m.name}</NavLink>)}
      </nav>
      <main>{error && <p role="alert">{error}</p>}<Outlet /></main>
    </div>
  </div>
}
