<script setup>
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { createAppeal, getServiceTypes } from '../api/appeals.js'

const router = useRouter()

const form = ref({
  title: '',
  serviceTypeId: 0,
  description: '',
})

const errors = ref({
  title: '',
  serviceTypeId: '',
  description: '',
})

const serviceTypes = ref([])
const isLoadingTypes = ref(true)
const loadError = ref('')
const isAuthError = ref(false)
const apiError = ref('')
const isSubmitting = ref(false)

async function loadDirectory() {
  isLoadingTypes.value = true
  loadError.value = ''
  isAuthError.value = false
  try {
    serviceTypes.value = await getServiceTypes()
  } catch (err) {
    isAuthError.value = err.status === 401
    loadError.value = err.message || 'Не удалось загрузить справочник услуг'
  } finally {
    isLoadingTypes.value = false
  }
}

onMounted(() => {
  loadDirectory()
})

async function onCreate() {
  if (isSubmitting.value || isLoadingTypes.value || loadError.value) {
    return
  }

  errors.value = {
    title: '',
    serviceTypeId: '',
    description: '',
  }
  apiError.value = ''

  const title = form.value.title.trim()
  const serviceTypeId = Number(form.value.serviceTypeId)
  const description = form.value.description.trim()

  let hasError = false

  if (title.length < 5 || title.length > 80) {
    errors.value.title = 'Тема: от 5 до 80 символов'
    hasError = true
  }

  if (!Number.isInteger(serviceTypeId) || serviceTypeId <= 0) {
    errors.value.serviceTypeId = 'Выберите категорию услуги из справочника'
    hasError = true
  }

  if (description.length < 10 || description.length > 500) {
    errors.value.description = 'Описание: от 10 до 500 символов'
    hasError = true
  }

  if (hasError) {
    return
  }

  isSubmitting.value = true

  try {
    await createAppeal({
      title,
      serviceTypeId,
      description,
    })

    form.value = {
      title: '',
      serviceTypeId: 0,
      description: '',
    }

    router.push('/')
  } catch (err) {
    apiError.value = err.message || 'Не удалось создать обращение'
    const serverErrors = err.data?.errors
    if (serverErrors) {
      const first = (v) => (Array.isArray(v) ? v[0] : v)
      const titleErr = serverErrors.title ?? serverErrors.Title
      const serviceErr = serverErrors.serviceTypeId ?? serverErrors.ServiceTypeId
      const descErr = serverErrors.description ?? serverErrors.Description
      if (titleErr) errors.value.title = first(titleErr)
      if (serviceErr) errors.value.serviceTypeId = first(serviceErr)
      if (descErr) errors.value.description = first(descErr)
    }
  } finally {
    isSubmitting.value = false
  }
}
</script>

<template>
  <main class="card">
    <h1>Создать обращение</h1>
    <p class="lead">
      Заполните три обязательных поля. Справочник услуг загружается с сервера (<code>GET /api/service-types</code>),
      запрос создания отправляется на <code>POST /api/appeals</code>.
    </p>

    <div v-if="loadError" class="api-error load-banner" role="alert">
      <span>{{ loadError }}</span>
      <div class="banner-actions">
        <router-link v-if="isAuthError" to="/login" class="btn-link">Войти</router-link>
        <button type="button" class="btn-retry" @click="loadDirectory">Повторить</button>
      </div>
    </div>

    <form class="app-form" novalidate @submit.prevent="onCreate">
      <div class="field">
        <label for="title">Тема, 5–80 символов</label>
        <input
          id="title"
          v-model="form.title"
          name="title"
          type="text"
          placeholder="Например: Выдача справки об обучении за 3 семестр"
          autofocus
        />
        <p v-if="errors.title" class="field-error">{{ errors.title }}</p>
      </div>

      <div class="field">
        <label for="serviceTypeId">Категория услуги (справочник)</label>
        <select
          id="serviceTypeId"
          v-model.number="form.serviceTypeId"
          name="serviceTypeId"
          :disabled="isLoadingTypes || Boolean(loadError)"
        >
          <option :value="0" disabled>
            {{ isLoadingTypes ? 'Загрузка справочника…' : 'Выберите категорию услуги…' }}
          </option>
          <option v-for="st in serviceTypes" :key="st.id" :value="st.id">
            {{ st.name }}
          </option>
        </select>
        <p v-if="errors.serviceTypeId" class="field-error">
          {{ errors.serviceTypeId }}
        </p>
      </div>

      <div class="field">
        <label for="description">Описание, 10–500 символов</label>
        <textarea
          id="description"
          v-model="form.description"
          name="description"
          rows="4"
          placeholder="Подробно опишите суть обращения и цель запроса..."
        ></textarea>
        <p v-if="errors.description" class="field-error">
          {{ errors.description }}
        </p>
      </div>

      <p v-if="apiError" class="api-error" role="alert">{{ apiError }}</p>

      <div class="form-actions">
        <button
          type="submit"
          class="btn-primary"
          :disabled="isSubmitting || isLoadingTypes || Boolean(loadError)"
        >
          {{ isSubmitting ? 'Создаём…' : 'Создать' }}
        </button>
      </div>
    </form>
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

.field input,
.field select,
.field textarea {
  padding: 10px 12px;
  border: 1px solid var(--border);
  border-radius: 6px;
  background-color: #ffffff;
  color: var(--text);
}

.field input:focus,
.field select:focus,
.field textarea:focus {
  outline: 2px solid var(--primary);
  outline-offset: 1px;
  border-color: var(--primary);
}

.field-error {
  margin: 0;
  color: #b91c1c;
  font-size: 0.875rem;
  font-weight: 500;
}

.api-error {
  margin: 0;
  padding: 10px 12px;
  border: 1px solid #fecaca;
  border-radius: 6px;
  background-color: #fef2f2;
  color: #991b1b;
  font-weight: 500;
  font-size: 0.92rem;
}

.load-banner {
  margin-bottom: 16px;
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: center;
  gap: 10px;
}

.banner-actions {
  display: flex;
  gap: 8px;
}

.btn-link,
.btn-retry {
  padding: 6px 12px;
  border: 1px solid #dc2626;
  border-radius: 6px;
  background-color: #ffffff;
  color: #991b1b;
  font-weight: 600;
  font-size: 0.85rem;
  text-decoration: none;
  cursor: pointer;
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

.btn-primary:hover:not(:disabled) {
  background-color: var(--primary-hover);
}

.btn-primary:disabled {
  opacity: 0.65;
  cursor: not-allowed;
}
</style>
