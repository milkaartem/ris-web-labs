import { getAuthToken } from '../authStore.js'
import { mockCreateAppeal, mockGetAppeals } from './mockAppeals.js'

// Рабочий режим (ЛР12): false по умолчанию, включается только если явно VITE_USE_MOCK=true
export const USE_MOCK = import.meta.env?.VITE_USE_MOCK === 'true'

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
  if (status === 429) {
    return new ApiError('Слишком много попыток входа. Подождите минуту (HTTP 429).', { status, data })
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

async function requestJson(path, { method = 'GET', body = null, useAuth = true } = {}) {
  const headers = body !== null ? { 'Content-Type': 'application/json' } : {}
  const finalHeaders = useAuth ? getAuthHeaders(headers) : headers

  let response
  try {
    response = await fetch(`${baseUrl}${path}`, {
      method,
      headers: finalHeaders,
      body: body !== null ? JSON.stringify(body) : undefined,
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

export async function loginUser(login, password) {
  return await requestJson('/api/auth/login', {
    method: 'POST',
    body: { login, password },
    useAuth: false,
  })
}

export async function getAppeals({ status = '', serviceTypeId = null, assignedToMe = false } = {}) {
  if (USE_MOCK) {
    const result = await mockGetAppeals()
    if (!result.ok) {
      throw buildHttpError(result.status, result.data)
    }
    return result.data
  }

  const params = new URLSearchParams()
  if (status) params.set('status', status)
  if (serviceTypeId) params.set('serviceTypeId', String(serviceTypeId))
  if (assignedToMe) params.set('assignedToMe', 'true')
  const qs = params.toString()
  const data = await requestJson(qs ? `/api/appeals?${qs}` : '/api/appeals')
  return Array.isArray(data) ? data : []
}

export async function getServiceTypes() {
  if (USE_MOCK) {
    return [
      { id: 1, name: 'Справка об обучении' },
      { id: 2, name: 'Перевод в другую группу' },
      { id: 3, name: 'Повышенная стипендия' },
      { id: 4, name: 'Дубликат студенческого билета' },
    ]
  }
  const data = await requestJson('/api/service-types')
  return Array.isArray(data) ? data : []
}

export async function getStaffUsers() {
  const data = await requestJson('/api/users/staff')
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

  return await requestJson('/api/appeals', {
    method: 'POST',
    body,
  })
}

export async function assignAppeal(id, assigneeUserId) {
  return await requestJson(`/api/appeals/${id}/assignee`, {
    method: 'PATCH',
    body: { assigneeUserId },
  })
}

export async function updateAppealStatus(id, status) {
  return await requestJson(`/api/appeals/${id}/status`, {
    method: 'PATCH',
    body: { status },
  })
}
