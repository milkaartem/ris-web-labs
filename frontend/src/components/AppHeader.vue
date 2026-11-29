<script setup>
import { useRouter } from 'vue-router'
import { authState, clearAuthSession } from '../authStore.js'

const router = useRouter()

function onLogout() {
  clearAuthSession()
  router.push('/login')
}
</script>

<template>
  <header class="app-header">
    <div class="brand">
      <span class="brand-title">Электронная приёмная деканата ИЦТЭ КГЭУ</span>
      <span class="brand-subtitle">Учёт обращений студентов</span>
    </div>

    <div class="header-right">
      <div class="session-badge" v-if="authState.user">
        <span class="session-user">{{ authState.user.fullName }} ({{ authState.user.role }})</span>
        <button type="button" class="btn-logout" @click="onLogout">Выйти</button>
      </div>
      <div class="session-badge session-guest" v-else>
        <span>Гость (вход не выполнен)</span>
      </div>

      <nav class="app-nav" aria-label="Навигация по экранам">
        <router-link to="/" class="nav-link" exact-active-class="active">
          Список
        </router-link>
        <router-link to="/new" class="nav-link" active-class="active">
          Создать
        </router-link>
        <router-link to="/login" class="nav-link" active-class="active">
          Вход
        </router-link>
      </nav>
    </div>
  </header>
</template>

<style scoped>
.app-header {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: center;
  gap: 16px;
  padding: 16px 20px;
  margin-bottom: 24px;
  background-color: var(--surface);
  border: 1px solid var(--border);
  border-radius: 10px;
}

.brand {
  display: flex;
  flex-direction: column;
}

.brand-title {
  font-size: 1.125rem;
  font-weight: 700;
  color: var(--primary);
}

.brand-subtitle {
  font-size: 0.875rem;
  color: var(--muted);
}

.header-right {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px;
}

.session-badge {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 6px 10px;
  border-radius: 6px;
  background-color: #f1f5f9;
  font-size: 0.85rem;
  color: var(--text);
}

.session-guest {
  color: var(--muted);
}

.btn-logout {
  padding: 4px 10px;
  border: 1px solid var(--border);
  border-radius: 4px;
  background-color: #ffffff;
  color: var(--text);
  font-size: 0.8rem;
  cursor: pointer;
}

.btn-logout:hover {
  border-color: var(--primary);
}

.app-nav {
  display: flex;
  gap: 8px;
}

.nav-link {
  padding: 8px 14px;
  border: 1px solid var(--border);
  border-radius: 6px;
  background-color: var(--surface);
  color: var(--text);
  text-decoration: none;
  font-weight: 500;
}

.nav-link:hover {
  border-color: var(--primary);
}

.nav-link.active {
  background-color: var(--primary);
  border-color: var(--primary);
  color: #ffffff;
}
</style>
