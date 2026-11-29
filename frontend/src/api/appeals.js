import { getAuthToken } from '../authStore.js'
import { mockCreateAppeal, mockGetAppeals } from './mockAppeals.js'

// Переключатель источника данных:
// true  — учебный mock
// false — реальные HTTP-запросы к ASP.NET Core Web API (ЛР11: JWT Bearer)
export const USE_MOCK = false

const baseUrl = import.meta.env?.VITE_API_BASE_URL || 'http://localhost:5000'

export class ApiError extends Error {
  constructor(message, { status = null, data = null, isNetworkError = false } = {}) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.data = data
    this.isNetworkError = isNetworkError
  }
}

function buildHttpError(status, data) {
  if (status === 400) {
    return new ApiError(data?.detail || 'Проверьте поля', { status, data })
  }
  if (status === 401) {
    return new ApiError(
      data?.detail || 'Требуется вход в систему (HTTP 401). Авторизуйтесь на странице /login.',
      { status, data }
    )
  }
  if (status === 403) {
    return new ApiError(
      data?.detail || 'Доступ запрещён для вашей роли (HTTP 403).',
      { status, data }
    )
  }
  if (status === 409) {
    return new ApiError(data?.detail || 'Конфликт правил процесса (HTTP 409).', { status, data })
  }
  if (status === 500) {
    return new ApiError('Сервер не смог обработать запрос', { status, data })
  }
  return new ApiError(`Ошибка запроса (HTTP ${status})`, { status, data })
}

async function parseJsonSafe(response) {
  const text = await response.text()
  if (!text) return null
  try {
    return JSON.parse(text)
  } catch {
    return null
  }
}

function getAuthHeaders(extra = {}) {
  const token = getAuthToken()
  if (!token) {
    return extra
  }
  return {
    ...extra,
    Authorization: `Bearer ${token}`,
  }
}

export async function loginUser(login, password) {
  let response
  try {
    response = await fetch(`${baseUrl}/api/auth/login`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ login, password }),
    })
  } catch {
    throw new ApiError('Нет связи с сервером. Проверьте, что backend запущен на ' + baseUrl, {
      isNetworkError: true,
    })
  }

  const data = await parseJsonSafe(response)
  if (!response.ok) {
    throw buildHttpError(response.status, data)
  }

  return data
}

export async function getAppeals() {
  if (USE_MOCK) {
    const result = await mockGetAppeals()
    if (!result.ok) {
      throw buildHttpError(result.status, result.data)
    }
    return result.data
  }

  let response
  try {
    response = await fetch(`${baseUrl}/api/appeals`, {
      headers: getAuthHeaders(),
    })
  } catch {
    throw new ApiError('Нет связи с сервером. Проверьте, что приложение запущено', {
      isNetworkError: true,
    })
  }

  const data = await parseJsonSafe(response)
  if (!response.ok) {
    throw buildHttpError(response.status, data)
  }

  return Array.isArray(data) ? data : []
}

export async function createAppeal(body) {
  if (USE_MOCK) {
    const result = await mockCreateAppeal(body)
    if (!result.ok) {
      throw buildHttpError(result.status, result.data)
    }
    return result.data
  }

  let response
  try {
    response = await fetch(`${baseUrl}/api/appeals`, {
      method: 'POST',
      headers: getAuthHeaders({ 'Content-Type': 'application/json' }),
      body: JSON.stringify(body),
    })
  } catch {
    throw new ApiError('Нет связи с сервером. Проверьте, что приложение запущено', {
      isNetworkError: true,
    })
  }

  const data = await parseJsonSafe(response)
  if (!response.ok) {
    throw buildHttpError(response.status, data)
  }

  return data
}
