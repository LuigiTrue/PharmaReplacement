import type { components, paths } from './schema'

export type Session = components['schemas']['SessionResponse']
export type LoginInput = components['schemas']['LoginRequest']
type ApiPath = keyof paths
type Csrf = components['schemas']['CsrfResponse']

export class ApiError extends Error {
  constructor(readonly status: number, message: string) { super(message) }
}

async function request(path: ApiPath, options?: RequestInit) {
  const response = await fetch(path, { credentials: 'same-origin', cache: 'no-store', ...options })
  if (!response.ok) {
    const problem = await response.json().catch(() => null)
    throw new ApiError(response.status, problem?.title ?? 'Não foi possível concluir a solicitação.')
  }
  return response
}

async function post(path: ApiPath, data?: LoginInput) {
  const csrf: Csrf = await (await request('/api/auth/csrf')).json()
  await request(path, {
    method: 'POST',
    headers: { 'X-CSRF-TOKEN': csrf.token, 'Content-Type': 'application/json' },
    body: data && JSON.stringify(data),
  })
}

export async function session(): Promise<Session | null> {
  try { return await (await request('/api/auth/me')).json() }
  catch (error) {
    if (error instanceof ApiError && error.status === 401) return null
    throw error
  }
}

export const login = (input: LoginInput) => post('/api/auth/login', input)
export const logout = () => post('/api/auth/logout')
