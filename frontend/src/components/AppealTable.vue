<script setup>
import { reactive } from 'vue'

const props = defineProps({
  items: {
    type: Array,
    required: true,
  },
  currentUser: {
    type: Object,
    default: null,
  },
  staffUsers: {
    type: Array,
    default: () => [],
  },
  serviceTypesMap: {
    type: Object,
    default: () => ({}),
  },
  busyId: {
    type: Number,
    default: null,
  },
})

const emit = defineEmits(['assign', 'change-status'])

const selectedAssignees = reactive({})

function getSelectedAssignee(item) {
  if (selectedAssignees[item.id] !== undefined) {
    return selectedAssignees[item.id]
  }
  if (item.assigneeUserId) {
    return item.assigneeUserId
  }
  return props.staffUsers[0]?.id ?? 0
}

function setSelectedAssignee(appealId, staffId) {
  selectedAssignees[appealId] = staffId
}

function resolveServiceType(serviceTypeId) {
  return props.serviceTypesMap[serviceTypeId] || `#${serviceTypeId}`
}

function resolveAssignee(assigneeUserId) {
  if (!assigneeUserId) return 'Не назначен'
  const found = props.staffUsers.find((u) => u.id === assigneeUserId)
  return found ? `${found.fullName} (id=${found.id})` : `Сотрудник id=${assigneeUserId}`
}

function onAssignClick(item) {
  const assigneeUserId = Number(getSelectedAssignee(item))
  if (!assigneeUserId) return
  emit('assign', { id: item.id, assigneeUserId })
}

function onStatusClick(item, status) {
  emit('change-status', { id: item.id, status })
}
</script>

<template>
  <div class="table-wrap">
    <table class="appeals-table">
      <thead>
        <tr>
          <th>ID</th>
          <th>Номер</th>
          <th>Тема</th>
          <th>Описание</th>
          <th>Услуга</th>
          <th>Исполнитель</th>
          <th>Статус</th>
          <th v-if="currentUser && (currentUser.role === 'ViceDean' || currentUser.role === 'Staff')">
            Действия
          </th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="item in items" :key="item.id">
          <td class="mono">{{ item.id }}</td>
          <td class="mono">{{ item.number }}</td>
          <td>{{ item.title }}</td>
          <td class="desc-cell">{{ item.description }}</td>
          <td>{{ resolveServiceType(item.serviceTypeId) }}</td>
          <td class="assignee-cell">{{ resolveAssignee(item.assigneeUserId) }}</td>
          <td>
            <span class="status-badge" :data-status="item.status">
              {{ item.statusTitle || item.status }}
            </span>
          </td>
          <td
            v-if="currentUser && (currentUser.role === 'ViceDean' || currentUser.role === 'Staff')"
            class="actions-cell"
          >
            <div v-if="currentUser.role === 'ViceDean'" class="action-group">
              <template v-if="item.status === 'New' && staffUsers.length > 0">
                <select
                  :aria-label="`Выбор исполнителя для обращения ${item.id}`"
                  :value="getSelectedAssignee(item)"
                  :disabled="busyId === item.id"
                  class="staff-select"
                  @change="setSelectedAssignee(item.id, Number($event.target.value))"
                >
                  <option v-for="st in staffUsers" :key="st.id" :value="st.id">
                    {{ st.fullName }}
                  </option>
                </select>
                <button
                  type="button"
                  class="btn-action"
                  :disabled="busyId === item.id"
                  @click="onAssignClick(item)"
                >
                  Назначить
                </button>
              </template>
              <button
                v-if="item.status === 'New' || item.status === 'InProgress'"
                type="button"
                class="btn-action btn-cancel"
                :disabled="busyId === item.id"
                @click="onStatusClick(item, 'Cancelled')"
              >
                Отменить
              </button>
            </div>

            <div
              v-else-if="currentUser.role === 'Staff' && item.assigneeUserId === currentUser.id"
              class="action-group"
            >
              <button
                v-if="item.status === 'New'"
                type="button"
                class="btn-action"
                :disabled="busyId === item.id"
                @click="onStatusClick(item, 'InProgress')"
              >
                В работу
              </button>
              <button
                v-if="item.status === 'InProgress'"
                type="button"
                class="btn-action btn-close"
                :disabled="busyId === item.id"
                @click="onStatusClick(item, 'Closed')"
              >
                Закрыть
              </button>
              <button
                v-if="item.status === 'New' || item.status === 'InProgress'"
                type="button"
                class="btn-action btn-cancel"
                :disabled="busyId === item.id"
                @click="onStatusClick(item, 'Cancelled')"
              >
                Отменить
              </button>
            </div>

            <span v-else class="muted-dash">—</span>
          </td>
        </tr>
      </tbody>
    </table>
  </div>
</template>

<style scoped>
.table-wrap {
  overflow-x: auto;
}

.appeals-table {
  width: 100%;
  border-collapse: collapse;
  text-align: left;
}

.appeals-table th,
.appeals-table td {
  padding: 10px 12px;
  border-bottom: 1px solid var(--border);
  vertical-align: middle;
}

.appeals-table th {
  font-size: 0.85rem;
  font-weight: 600;
  color: var(--muted);
  background-color: #f8fafc;
}

.mono {
  font-family: ui-monospace, Consolas, monospace;
  font-size: 0.88rem;
  white-space: nowrap;
}

.desc-cell {
  max-width: 280px;
  word-break: break-word;
  font-size: 0.88rem;
  color: var(--text);
}

.assignee-cell {
  font-size: 0.85rem;
  color: var(--text);
}

.actions-cell {
  min-width: 210px;
}

.action-group {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
}

.staff-select {
  padding: 5px 8px;
  border: 1px solid var(--border);
  border-radius: 5px;
  background-color: #ffffff;
  font-size: 0.82rem;
  max-width: 185px;
}

.btn-action {
  padding: 5px 10px;
  border: 1px solid var(--primary);
  border-radius: 5px;
  background-color: var(--primary);
  color: #ffffff;
  font-size: 0.82rem;
  font-weight: 600;
  cursor: pointer;
}

.btn-action:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.btn-close {
  border-color: #15803d;
  background-color: #15803d;
}

.btn-cancel {
  border-color: #dc2626;
  background-color: #ffffff;
  color: #991b1b;
}

.muted-dash {
  color: var(--muted);
}

.status-badge {
  display: inline-block;
  padding: 3px 10px;
  border-radius: 999px;
  font-size: 0.8125rem;
  font-weight: 600;
  white-space: nowrap;
}

.status-badge[data-status='New'] {
  background-color: #dbeafe;
  color: #1e40af;
}

.status-badge[data-status='InProgress'] {
  background-color: #fef3c7;
  color: #92400e;
}

.status-badge[data-status='Closed'] {
  background-color: #dcfce7;
  color: #166534;
}

.status-badge[data-status='Cancelled'] {
  background-color: #fee2e2;
  color: #991b1b;
}
</style>
