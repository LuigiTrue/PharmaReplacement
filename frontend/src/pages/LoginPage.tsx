import { useState, type FormEvent } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { login } from '../api/client'
import { useSession } from '../auth/SessionProvider'

export function LoginPage() {
  const { user, refresh } = useSession()
  const location = useLocation()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const from = location.state?.from
  if (user) return <Navigate replace to={typeof from === 'string' && /^\/(?![\/\\])/.test(from) ? from : '/Home'} />

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy) return
    const form = new FormData(event.currentTarget)
    setError('')
    setBusy(true)
    try {
      await login({ username: String(form.get('username')), password: String(form.get('password')), rememberMe: form.has('remember') })
      await refresh()
    } catch (e) { setError(e instanceof Error ? e.message : 'Falha ao entrar.') }
    finally { setBusy(false) }
  }

  return <main className="login">
    <p>RepyPharma</p><h1>Entrar</h1>
    <form onSubmit={submit}>
      <label>Usuário ou e-mail<input name="username" autoComplete="username" required autoFocus /></label>
      <label>Senha<input name="password" type="password" autoComplete="current-password" required /></label>
      <label className="check"><input name="remember" type="checkbox" /> Manter sessão</label>
      {error && <p role="alert">{error}</p>}
      <button type="submit" disabled={busy}>{busy ? 'Entrando…' : 'Entrar'}</button>
    </form>
  </main>
}
