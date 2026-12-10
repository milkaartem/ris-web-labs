# Отчёт по лабораторной работе №12
## Тема: «Сквозная сборка (Vue + ASP.NET Core Web API + PostgreSQL)»

- **Дисциплина:** РИС и Web (Б1.В.ДЭ.01.02.02)
- **Вуз:** Казанский государственный энергетический университет (КГЭУ) · ИЦТЭ
- **Студент:** Югин Артем
- **Группа:** ТРИС-2-23
- **Тема №9:** «Обращения в деканат» («Электронная приёмная деканата ИЦТЭ КГЭУ»)
- **Контур стенда:** Vue 3 + Vite (`http://localhost:5173`) → ASP.NET Core 8 Web API (`http://localhost:5000`) → PostgreSQL 16 (`localhost:5433` / порт контейнера `5434`)

---

## 1. Цель работы
Собрать единый работающий сквозной контур с отключённым mock-режимом (`VITE_USE_MOCK=false`), настроенным CORS только для `http://localhost:5173` и справочником услуг из БД (`GET /api/service-types`), пройти все три обязательных критерия приёмки через интерфейс браузера на одном и том же `id` и подтвердить сохранение записи в PostgreSQL после перезапуска API.

---

## 2. Доработки контура

1. **Справочники и выбор из БД (закрытие #5):**
   - Добавлен [ServiceTypesController.cs](../../backend/Controllers/ServiceTypesController.cs) (`GET /api/service-types`, `[Authorize]`) и [UsersController.cs](../../backend/Controllers/UsersController.cs) (`GET /api/users/staff`, `[Authorize(Roles = "ViceDean")]`).
   - На странице [AppealNew.vue](../../frontend/src/pages/AppealNew.vue) ручной ввод числа `serviceTypeId` заменён на выпадающий список `<select>`, загружаемый с сервера; на [AppealList.vue](../../frontend/src/pages/AppealList.vue) и в [AppealTable.vue](../../frontend/src/components/AppealTable.vue) добавлены назначение сотрудника (`ViceDean`), перевод статуса (`Staff`: «В работу», «Закрыть», «Отменить») и фильтр `?assignedToMe=true`.
   - В `frontend/.env.example` и `frontend/.env` зафиксированы `VITE_API_BASE_URL=http://localhost:5000` и `VITE_USE_MOCK=false`.
2. **CORS и конфигурация:**
   - В [Program.cs](../../backend/Program.cs) политика CORS разрешает исключительно `http://localhost:5173` и `http://127.0.0.1:5173` (без `*`); обновлена мета-информация `/info` (`0.5.0-lab12`).
3. **Артефакты в `/docs`:**
   - [acceptance-check.md](../acceptance-check.md) — таблица трёх критериев ЛР1 с колонкой «куда смотреть (UI / Network / SQL)».
   - [known-defects.md](../known-defects.md) — список известных ограничений, включая хранение JWT в `localStorage` (закрытие #21).

---

## 3. Сквозной прогон одного `id` (UI + Network + PostgreSQL + рестарт)

Зафиксированный идентификатор сквозной проверки: **`id = 9` · `number = ОБР-2026-0009`**.

1. **Шаг 1 (`Student`: `artem.yugin@kgeu.ru`):** вход на `/login` (`POST /api/auth/login` → `200`), переход на `/new`, загрузка справочника (`GET /api/service-types` → `200`), выбор «Справка об обучении» (`serviceTypeId: 1`), ввод темы `Сквозная проверка стенда ЛР12` и описания, создание (`POST http://localhost:5000/api/appeals` → `201`). На `/` появилась строка `9 | ОБР-2026-0009 | New`.
2. **Шаг 2 (`ViceDean`: `galeev.mr@kgeu.ru`):** выход → вход, на `/` выбор `Соколова Елена Сергеевна` (`id=2`) для строки `id=9` и нажатие «Назначить» (`PATCH /api/appeals/9/assignee` → `200`). Статус остался `New`.
3. **Шаг 3 (`Staff`: `sokolova.es@kgeu.ru`):** выход → вход, на `/` нажатие «В работу» у строки `id=9` (`PATCH /api/appeals/9/status` → `200`), статус стал `InProgress`.

![Сквозная проверка стенда ЛР12: запись id=9 ОБР-2026-0009 в статусе InProgress](img/lab-12-e2e-ui.png)

4. **Проверка в PostgreSQL (`psql`):**
   ```sql
   SELECT id, number, title, status, assignee_user_id
   FROM appeals
   WHERE id = 9;
   ```
   ```text
    id |    number     |             title             |   status   | assignee_user_id 
   ----+---------------+-------------------------------+------------+------------------
     9 | ОБР-2026-0009 | Сквозная проверка стенда ЛР12 | InProgress |                2
   (1 row)
   ```

5. **Проверка после рестарта API:** процесс `dotnet run` остановлен и запущен повторно; запрос `GET http://localhost:5000/api/appeals/9` с JWT сотрудника вернул `HTTP 200 OK` с теми же данными (`id: 9`, `number: "ОБР-2026-0009"`, `status: "InProgress"`, `assigneeUserId: 2`).

---

## 4. Чеклист перед сдачей

| Проверка | Статус |
|----------|--------|
| `VITE_USE_MOCK=false`, запросы Vue UI идут на `http://localhost:5000` | да |
| CORS разрешён для конкретного origin `http://localhost:5173` (не `*`) | да |
| Все 3 критерия пройдены через UI с одним `id = 9` (`ОБР-2026-0009`) | да |
| Тот же `id = 9` подтверждён в PostgreSQL и после рестарта API | да |
| Таблица приёмки в [docs/acceptance-check.md](../acceptance-check.md) | да |
| Список известных дефектов в [docs/known-defects.md](../known-defects.md) | да |
| Самодостаточный `README.md` (стек, версии, БД, секреты, запуск, сценарий проверки) | да |
| В `.gitignore` исключены `.env`, `node_modules`, `bin`, `obj`; секреты не закоммичены | да |

---

## 5. Ответы на контрольные вопросы защиты

1. **Почему браузер выдаёт ошибку CORS и почему не стоит ставить `AllowAnyOrigin` (`*`)?**  
   *Ответ:* Порты `5173` и `5000` образуют разные origin (`http://localhost:5173` ≠ `http://localhost:5000`), поэтому браузер блокирует чтение ответа JavaScript без явного заголовка `Access-Control-Allow-Origin` от сервера. Ставить `*` небезопасно (а в сочетании с credentials/cookie ещё и запрещено спецификацией браузера), поэтому в `Program.cs` явно указан разрешённый адрес фронтенда `http://localhost:5173`.

2. **Как отличить CORS-ошибку от ошибки сервера `500` в DevTools?**  
   *Ответ:* При проблеме CORS запрос в Network красный без HTTP-кода ответа (или помечен `CORS error`), хотя тот же URL в Swagger работает; в Console браузер пишет сообщение о блокировке `Access-Control-Allow-Origin`. При ошибке `500` браузер показывает конкретный HTTP-статус `500` и тело `ProblemDetails` от сервера.

3. **Почему нельзя показывать на защите данные из разных источников (мок в UI, другой объект в Swagger и старую строку в pgAdmin)?**  
   *Ответ:* Сквозная проверка подтверждает реальную связку клиент → API → БД: один и тот же машинный `id` и номер `number`, созданный пользователем в UI, должен пройти по сети в `POST /api/appeals`, записаться в таблицу `appeals` в PostgreSQL и пережить перезапуск API.
