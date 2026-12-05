import { Navigate } from 'react-router-dom'
import { useSession } from '../auth/SessionProvider'

export function ModulePage({ name, restricted }: { name: string; restricted: boolean }) {
  const { user } = useSession()
  if (restricted && !user?.canReadModules) return <Navigate replace to="/acesso-negado" />
  return <><h1>{name}</h1><p>A interface deste módulo será desenvolvida em uma próxima etapa.</p></>
}
