import { ref } from 'vue'

const STORAGE_KEY = 'deanery_auth_v1'

function loadStoredSession() {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    if (!raw) return { token: '', user: null }
    const parsed = JSON.parse(raw)
    if (parsed && typeof parsed.token === 'string' && parsed.user) {
      return { token: parsed.token, user: parsed.user }
    }
  } catch {
    // ignore storage errors
  }
  return { token: '', user: null }
}

export const authState = ref(loadStoredSession())

export function setAuthSession(loginResponse) {
  const next = {
    token: loginResponse?.accessToken || '',
    user: loginResponse?.user || null,
  }
  authState.value = next
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(next))
  } catch {
    // ignore storage errors
  }
}

export function clearAuthSession() {
  authState.value = { token: '', user: null }
  try {
    localStorage.removeItem(STORAGE_KEY)
  } catch {
    // ignore storage errors
  }
}

export function getAuthToken() {
  return authState.value.token || ''
}
