<script setup>
import { computed, onMounted, ref } from 'vue'
import {
  assignAppeal,
  getAppeals,
  getServiceTypes,
  getStaffUsers,
  updateAppealStatus,
} from '../api/appeals.js'
import { items, setItems } from '../appealsStore.js'
import { authState } from '../authStore.js'
import AppealTable from '../components/AppealTable.vue'

// 'loading' | 'empty' | 'data' | 'error'
const screen = ref('loading')
const errorMessage = ref('')
const actionError = ref('')
const isAuthError = ref(false)
const onlyAssignedToMe = ref(false)
const staffUsers = ref([])
const serviceTypes = ref([])
const busyId = ref(null)

const serviceTypesMap = computed(() => {
  const map = {}
  for (const st of serviceTypes.value) {
    map[st.id] = st.name
  }
  return map
})

async function loadList() {
  screen.value = 'loading'
  errorMessage.value = ''
  actionError.value = ''
  isAuthError.value = false

  try {
    const isViceDean = authState.value.user?.role === 'ViceDean'
    const isStaff = authState.value.user?.role === 'Staff'

    const [list, typesList, staffList] = await Promise.all([
      getAppeals({ assignedToMe: isStaff && onlyAssignedToMe.value }),
      getServiceTypes(),
      isViceDean ? getStaffUsers() : Promise.resolve([]),
    ])

    serviceTypes.value = typesList
    staffUsers.value = staffList
    setItems(list)
    screen.value = list.length === 0 ? 'empty' : 'data'
  } catch (err) {
    isAuthError.value = err.status === 401
    errorMessage.value = err.message || 'Не удалось загрузить список обращений'
    screen.value = 'error'
  }
}

async function handleAssign({ id, assigneeUserId }) {
  actionError.value = ''
  busyId.value = id
  try {
    await assignAppeal(id, assigneeUserId)
    await loadList()
  } catch (err) {
    actionError.value = err.message || 'Не удалось назначить исполнителя'
  } finally {
    busyId.value = null
  }
}

async function handleChangeStatus({ id, status }) {
  actionError.value = ''
  busyId.value = id
  try {
    await updateAppealStatus(id, status)
    await loadList()
  } catch (err) {
    actionError.value = err.message || 'Не удалось изменить статус'
  } finally {
    busyId.value = null
  }
}

onMounted(() => {
  loadList()
})
</script>

<template>
  <main class="card">
    <div class="list-header">
      <div>
        <h1>Список обращений</h1>
        <p class="lead">
          Реестр обращений студентов в деканат. Данные загружаются через модуль <code>src/api/appeals.js</code>.
        </p>
      </div>

      <div v-if="authState.user" class="toolbar">
        <label v-if="authState.user.role === 'Staff'" class="filter-toggle">
          <input v-model="onlyAssignedToMe" type="checkbox" @change="loadList" />
          <span>Только мои (?assignedToMe=true)</span>
        </label>
        <button type="button" class="btn-refresh" @click="loadList">Обновить</button>
      </div>
    </div>

    <p v-if="actionError" class="action-error" role="alert">{{ actionError }}</p>

    <p v-if="screen === 'loading'" class="state-box">Загрузка…</p>

    <p v-else-if="screen === 'empty'" class="state-box">Записей пока нет</p>

    <AppealTable
      v-else-if="screen === 'data'"
      :items="items"
      :current-user="authState.user"
      :staff-users="staffUsers"
      :service-types-map="serviceTypesMap"
      :busy-id="busyId"
      @assign="handleAssign"
      @change-status="handleChangeStatus"
    />

    <div v-else class="error-box" role="alert">
      <p class="error-text">{{ errorMessage }}</p>
      <div class="error-actions">
        <router-link v-if="isAuthError" to="/login" class="btn-retry btn-login-link">Войти</router-link>
        <button type="button" class="btn-retry" @click="loadList">Повторить</button>
      </div>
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

.list-header {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: flex-start;
  gap: 12px;
  margin-bottom: 16px;
}

h1 {
  margin: 0 0 8px;
  font-size: 1.5rem;
  color: var(--text);
}

.lead {
  margin: 0;
  color: var(--muted);
  font-size: 0.95rem;
}

.toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px;
}

.filter-toggle {
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 0.875rem;
  color: var(--text);
  cursor: pointer;
}

.btn-refresh {
  padding: 6px 12px;
  border: 1px solid var(--border);
  border-radius: 6px;
  background-color: #ffffff;
  color: var(--text);
  font-size: 0.85rem;
  font-weight: 500;
  cursor: pointer;
}

.btn-refresh:hover {
  border-color: var(--primary);
}

.action-error {
  margin: 0 0 14px;
  padding: 10px 14px;
  border: 1px solid #fecaca;
  border-radius: 8px;
  background-color: #fef2f2;
  color: #991b1b;
  font-weight: 500;
  font-size: 0.9rem;
}

.state-box {
  margin: 0;
  padding: 20px;
  border: 1px dashed var(--border);
  border-radius: 8px;
  color: var(--muted);
  text-align: center;
}

.error-box {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: center;
  gap: 12px;
  padding: 16px;
  border: 1px solid #fecaca;
  border-radius: 8px;
  background-color: #fef2f2;
}

.error-text {
  margin: 0;
  color: #991b1b;
  font-weight: 500;
}

.btn-retry {
  padding: 8px 14px;
  border: 1px solid #dc2626;
  border-radius: 6px;
  background-color: #ffffff;
  color: #991b1b;
  font-weight: 600;
  cursor: pointer;
}

.btn-retry:hover {
  background-color: #fee2e2;
}

.error-actions {
  display: flex;
  gap: 8px;
}

.btn-login-link {
  text-decoration: none;
  display: inline-block;
}
</style>
