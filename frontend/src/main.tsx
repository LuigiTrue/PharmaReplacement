import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter, Link, Navigate, Route, Routes } from 'react-router-dom'
import { SessionProvider } from './auth/SessionProvider'
import { Shell } from './components/Shell'
import { LoginPage } from './pages/LoginPage'
import { ModulePage } from './pages/ModulePage'
import { modules } from './modules'
import './style.css'

createRoot(document.getElementById('root')!).render(
  <StrictMode><BrowserRouter><SessionProvider><Routes>
    <Route path="/" element={<Navigate replace to="/Home" />} />
    <Route path="/Login" element={<LoginPage />} />
    <Route element={<Shell />}>
      <Route path="/Home" element={<><h1>Início</h1><p>Selecione um módulo no menu para começar.</p></>} />
      {modules.flatMap(m => [m.path, ...m.aliases].map(path =>
        <Route key={path} path={path} element={<ModulePage name={m.name} restricted={m.restricted} />} />))}
      <Route path="/acesso-negado" element={<><h1>Acesso não autorizado</h1><p>Seu perfil não tem acesso a este módulo.</p><Link to="/Home">Voltar ao início</Link></>} />
    </Route>
    <Route path="*" element={<main><h1>Página não encontrada</h1><Link to="/Home">Voltar ao início</Link></main>} />
  </Routes></SessionProvider></BrowserRouter></StrictMode>,
)
