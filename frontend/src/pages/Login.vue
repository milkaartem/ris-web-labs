<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { loginUser } from '../api/appeals.js'
import { authState, clearAuthSession, setAuthSession } from '../authStore.js'

const router = useRouter()

const loginForm = ref({
  login: '',
  password: '',
})

const errorMessage = ref('')
const isSubmitting = ref(false)

async function handleLoginSubmit() {
  if (isSubmitting.value) return

  errorMessage.value = ''
  const login = loginForm.value.login.trim()
  const password = loginForm.value.password

  if (!login || !password) {
    errorMessage.value = 'Укажите логин (email) и пароль.'
    return
  }

  isSubmitting.value = true
  try {
    const response = await loginUser(login, password)
    setAuthSession(response)
    loginForm.value.password = ''
    router.push('/')
  } catch (err) {
    errorMessage.value = err.message || 'Не удалось выполнить вход'
  } finally {
    isSubmitting.value = false
  }
}

function handleLogout() {
  clearAuthSession()
}
</script>

<template>
  <main class="card">
    <h1>Вход в систему</h1>
    <p class="lead">
      Аутентификация по логину и паролю с выдачей JWT Bearer (<code>POST /api/auth/login</code>).
    </p>

    <div v-if="authState.user" class="notice">
      Вы вошли как <strong>{{ authState.user.fullName }}</strong> ({{ authState.user.email }},
      роль: <code>{{ authState.user.role }}</code>).
      <button type="button" class="btn-secondary" @click="handleLogout">Выйти</button>
    </div>

    <form class="app-form" novalidate @submit.prevent="handleLoginSubmit">
      <div class="field">
        <label for="login">Логин (корпоративная почта)</label>
        <input
          id="login"
          v-model="loginForm.login"
          name="login"
          type="text"
          placeholder="artem.yugin@kgeu.ru"
          autofocus
        />
      </div>

      <div class="field">
        <label for="password">Пароль</label>
        <input
          id="password"
          v-model="loginForm.password"
          name="password"
          type="password"
          placeholder="Введите пароль"
        />
      </div>

      <p v-if="errorMessage" class="api-error" role="alert">{{ errorMessage }}</p>

      <div class="form-actions">
        <button type="submit" class="btn-primary" :disabled="isSubmitting">
          {{ isSubmitting ? 'Выполняется вход…' : 'Войти' }}
        </button>
      </div>
    </form>

    <div class="demo-accounts">
      <p class="demo-title">Учебные учётные записи (пароли в БД хранятся как PBKDF2-хэш):</p>
      <ul>
        <li><code>artem.yugin@kgeu.ru</code> — Студент (<code>Student</code>), пароль: <code>StudentPass123!</code></li>
        <li><code>galeev.mr@kgeu.ru</code> — Зам. декана (<code>ViceDean</code>), пароль: <code>ViceDeanPass123!</code></li>
        <li><code>sokolova.es@kgeu.ru</code> — Сотрудник (<code>Staff</code>), пароль: <code>StaffPass123!</code></li>
        <li><code>petrov.da@kgeu.ru</code> — Сотрудник 2 (<code>Staff</code>), пароль: <code>StaffPass123!</code></li>
      </ul>
    </div>
  </main>
</template>

<style scoped>
.card {
  padding: 24px;
  background-color: var(--surface);
  border: 1px solid var(--border);
  border-radius: 10px;
}

h1 {
  margin: 0 0 8px;
  font-size: 1.5rem;
  color: var(--text);
}

.lead {
  margin: 0 0 20px;
  color: var(--muted);
  font-size: 0.95rem;
}

.app-form {
  max-width: 560px;
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.field {
  display: flex;
  flex-direction: column;
  gap: 6px;
}

.field label {
  font-weight: 600;
  font-size: 0.95rem;
  color: var(--text);
}

.field input {
  padding: 10px 12px;
  border: 1px solid var(--border);
  border-radius: 6px;
  background-color: #ffffff;
  color: var(--text);
}

.field input:focus {
  outline: 2px solid var(--primary);
  outline-offset: 1px;
  border-color: var(--primary);
}

.form-actions {
  margin-top: 4px;
}

.btn-primary {
  padding: 10px 18px;
  border: none;
  border-radius: 6px;
  background-color: var(--primary);
  color: #ffffff;
  font-weight: 600;
  cursor: pointer;
}

.btn-primary:hover {
  background-color: var(--primary-hover);
}

.btn-primary:disabled {
  opacity: 0.7;
  cursor: not-allowed;
}

.btn-secondary {
  margin-left: 10px;
  padding: 4px 10px;
  border: 1px solid #93c5fd;
  border-radius: 4px;
  background-color: #ffffff;
  color: #1e3a8a;
  cursor: pointer;
}

.notice {
  margin: 0 0 16px;
  padding: 10px 12px;
  border-radius: 6px;
  background-color: #eff6ff;
  border: 1px solid #bfdbfe;
  color: #1e3a8a;
  font-size: 0.9rem;
}

.api-error {
  margin: 0;
  padding: 10px 12px;
  border-radius: 6px;
  border: 1px solid #fecaca;
  background-color: #fef2f2;
  color: #991b1b;
  font-size: 0.9rem;
}

.demo-accounts {
  margin-top: 24px;
  padding: 12px 14px;
  border-radius: 8px;
  background-color: #f8fafc;
  border: 1px solid var(--border);
  font-size: 0.875rem;
  color: var(--muted);
}

.demo-title {
  margin: 0 0 8px;
  font-weight: 600;
  color: var(--text);
}

.demo-accounts ul {
  margin: 0;
  padding-left: 18px;
  display: flex;
  flex-direction: column;
  gap: 4px;
}
</style>
