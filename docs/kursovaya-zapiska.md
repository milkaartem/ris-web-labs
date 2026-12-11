# Пояснительная записка курсовой работы

| Поле | Значение |
|------|----------|
| Дисциплина | Б1.В.ДЭ.01.02.02 · РИС и Web |
| Студент / группа | Югин Артем · ТРИС-2-23 |
| Тема | Тема №9: «Обращения в деканат» («Электронная приёмная деканата ИЦТЭ КГЭУ») |
| Кафедра / институт | ИЦТЭ · КГЭУ |
| Год | 2026/2027 |

---

## 1. Анализ и требования

Заказчиком системы выступает деканат Института цифровых технологий и экономики (ИЦТЭ) КГЭУ. До автоматизации обращения студентов (справки об обучении, переводы, повышенная стипендия, дубликаты студенческих билетов) поступали разрозненно через очные визиты, звонки, электронную почту и мессенджеры, что приводило к потере заявок и отсутствию единого реестра статусов.

В рамках семестрового MVP реализован цифровой реестр на три роли с разделением прав:
- **Студент** (`Student`) создаёт обращение и просматривает свои обращения;
- **Заместитель декана** (`ViceDean`) просматривает весь реестр, назначает ответственного сотрудника (не изменяя статус) и может отменить обращение (`Cancelled`);
- **Сотрудник деканата** (`Staff`) переводит назначенные именно ему обращения по жизненному циклу (`New` $\to$ `InProgress` $\to$ `Closed` / `Cancelled`).

Три обязательных критерия приёмки (Дано / Когда / Тогда):
1. **Создать объект:** Студент авторизован $\to$ заполняет тему (5–80 симв.), выбирает услугу из справочника (`serviceTypeId`) и вводит описание (10–500 симв.) $\to$ `POST /api/appeals` возвращает `201 Created`, статус `New`, генерируется номер `ОБР-<год>-<id>`.
2. **Назначить исполнителя:** Обращение в статусе `New`, вошёл `ViceDean` $\to$ выбирает сотрудника роли `Staff` $\to$ `PATCH /api/appeals/{id}/assignee` возвращает `200 OK`, сохраняет `assigneeUserId`, статус остаётся `New`.
3. **В работу:** Вошёл назначенный `Staff` $\to$ переводит своё обращение в `InProgress` $\to$ `PATCH /api/appeals/{id}/status` возвращает `200 OK`; чужой сотрудник получает `403 Forbidden`.

**Артефакты:** заявка на тему [`docs/project-proposal.md`](project-proposal.md), техническое задание [`docs/lab-01-requirements.md`](lab-01-requirements.md).

---

## 2. Проектирование и архитектура

Система построена по классической трёхузловой схеме (`Vue 3 :5173` $\to$ `ASP.NET Core Web API :5000` $\to$ `PostgreSQL 16`):

> **это архитектура web-ИС семестра**

Браузер никогда не обращается к PostgreSQL напрямую: учётные данные БД не могут храниться на клиенте, а сервер приложений является единой точкой авторизации, валидации бизнес-правил и изоляции контура данных.

Модель данных нормализована до 3НФ (категория услуги вынесена в таблицу-справочник `service_types`, связанную через `service_type_id`), в `appeals` реализованы PK `id`, уникальный номер `number`, внешние ключи `created_by_user_id` и `assignee_user_id` (`NULL` допустим), `CHECK` на длину заголовка/описания и четыре допустимых статуса (`New`, `InProgress`, `Closed`, `Cancelled`). Назначение и смена статуса разнесены на два независимых `PATCH`-эндпоинта.

**Артефакты:** архитектурная схема [`docs/architecture.md`](architecture.md), модель данных и ER-схема [`docs/data-model.md`](data-model.md), спецификация REST API [`docs/api-contract.md`](api-contract.md), трассировочная матрица [`docs/requirements-matrix.md`](requirements-matrix.md), отчёт [`docs/reports/lab-02.md`](reports/lab-02.md).

---

## 3. Клиентская часть (UI)

Клиентское одностраничное приложение реализовано на **Vue 3 + Vite + `vue-router`** на языке JavaScript (`frontend/`), без сторонних UI-фреймворков, без TypeScript и без Pinia. HTTP-взаимодействие инкапсулировано в [`frontend/src/api/appeals.js`](../frontend/src/api/appeals.js) через стандартный `fetch` с поддержкой переключения `VITE_USE_MOCK=false` (рабочий режим к `http://localhost:5000`).

Три основных маршрута ([`frontend/src/router.js`](../frontend/src/router.js)):
- `/` — реестр обращений ([`AppealList.vue`](../frontend/src/pages/AppealList.vue), таблица [`AppealTable.vue`](../frontend/src/components/AppealTable.vue)): состояния *загрузка / пусто / данные / ошибка*, фильтр `?assignedToMe=true` для `Staff`, действия назначения и смены статуса;
- `/new` — создание обращения ([`AppealNew.vue`](../frontend/src/pages/AppealNew.vue)): выпадающий список услуг из `GET /api/service-types`, клиентская валидация и разбор серверных ошибок `ValidationProblemDetails`;
- `/login` — экран входа ([`Login.vue`](../frontend/src/pages/Login.vue)): отправка логина и пароля на `POST /api/auth/login`, хранение JWT и профиля в [`authStore.js`](../frontend/src/authStore.js) и отображение текущей роли в [`AppHeader.vue`](../frontend/src/components/AppHeader.vue).

**Артефакты:** каталог [`frontend/`](../frontend/), отчёты ЛР3–ЛР6 ([`lab-03.md`](reports/lab-03.md), [`lab-04.md`](reports/lab-04.md), [`lab-05.md`](reports/lab-05.md), [`lab-06.md`](reports/lab-06.md)), скриншот сквозного прогона [`docs/reports/img/lab-12-e2e-ui.png`](reports/img/lab-12-e2e-ui.png).

---

## 4. Сервер и программный интерфейс (API)

Серверная часть разработана на **ASP.NET Core 8 Web API** (`backend/`). Выдержана слоистая архитектура: контроллеры ([`AppealsController.cs`](../backend/Controllers/AppealsController.cs), [`AuthController.cs`](../backend/Controllers/AuthController.cs), [`ServiceTypesController.cs`](../backend/Controllers/ServiceTypesController.cs), [`UsersController.cs`](../backend/Controllers/UsersController.cs)) → сервисы (`IAppealService` / [`AppealService.cs`](../backend/Services/AppealService.cs), `IAuthService` / [`AuthService.cs`](../backend/Services/AuthService.cs)) → слой хранения (`IAppealStore` / [`EfAppealStore.cs`](../backend/Data/EfAppealStore.cs)) → [`AppDbContext.cs`](../backend/Data/AppDbContext.cs).

Реализованы:
- строгие DTO-контракты ([`backend/Dtos/`](../backend/Dtos/)) и перечисления [`UserRole` / `AppealStatus`](../backend/Models/Enums.cs);
- глобальный перехват исключений [`GlobalExceptionHandler.cs`](../backend/Infrastructure/GlobalExceptionHandler.cs) + `AddProblemDetails` с возвратом `traceId` без утечки стека вызовов;
- SQL-проекции `.Select(a => new AppealResponse { ... })` в `EfAppealStore`, раздельные `PATCH /api/appeals/{id}/assignee` и `PATCH /api/appeals/{id}/status`, а также коды ответов `200 / 201 / 400 / 401 / 403 / 404 / 409 / 429 / 500`.

**Артефакты:** каталог [`backend/`](../backend/), коллекция запросов [`docs/api-collection/appeals.postman_collection.json`](api-collection/appeals.postman_collection.json), отчёты [`lab-07.md`](reports/lab-07.md), [`lab-08.md`](reports/lab-08.md).

---

## 5. База данных

Персистентное хранение организовано в **PostgreSQL 16** через **EF Core 8 (`Npgsql.EntityFrameworkCore.PostgreSQL`)**.

- SQL-скрипты ручного развёртывания и проверок расположены в [`db/schema.sql`](../db/schema.sql), [`db/seed.sql`](../db/seed.sql), [`db/queries.sql`](../db/queries.sql) (в `snake_case`, с PK, FK, `CHECK`, индексами по статусу, услуге, дате и внешним ключам, а также функциональным индексом `users_email_lower_idx`).
- Версионирование схемы в Git ведётся через миграции [`backend/Migrations/`](../backend/Migrations/) (`InitialCreate`, `ChangeColumnsToVarchar`, `AddUserPasswordHash`, `OptimizeDbIndexesAndPasswordHash`, `SyncEnumAndDateTimeOffsetSnapshot`).
- Секрет подключения `ConnectionStrings:Default` и ключ подписи JWT хранятся локально в `dotnet user-secrets` вне Git (шаблон — [`backend/appsettings.Development.json.example`](../backend/appsettings.Development.json.example)).
- Сохранность данных после перезапуска API доказана в ЛР10, ЛР12 и повторной приёмке ЛР13.

**Артефакты:** каталог [`db/`](../db/), [`backend/Migrations/`](../backend/Migrations/), отчёты [`lab-09.md`](reports/lab-09.md), [`lab-10.md`](reports/lab-10.md).

---

## 6. Безопасность и тестирование

- **Аутентификация (`401`):** JWT Bearer в заголовке `Authorization`, эндпоинт `POST /api/auth/login` защищён rate limiter-ом (`5` попыток/мин с IP → `429`), `DummyHash`-проверкой против перебора email по времени ответа и логированием неудачных попыток (`LogWarning`).
- **Хранение паролей:** криптографический хэш `PasswordHasher<User>` (PBKDF2-HMAC-SHA512 с уникальной солью для каждой строки, столбец `users.password_hash`).
- **Авторизация и защита чужих объектов (`403`):** `[Authorize(Roles = ...)]` на контроллерах и проверка `appeal.AssigneeUserId == actorUserId` в `AppealService.UpdateStatusAsync` (для `Student` в `GetAll`/`GetById` — фильтрация по `created_by_user_id`).
- **Защита от XSS:** пользовательский текст (тема и описание) рендерится в Vue через `{{ ... }}` без `v-html`; ввод `<script>alert(1)</script>` отображается как текст.
- **CORS:** разрешён только локальный origin фронтенда `http://localhost:5173` (`http://127.0.0.1:5173`).

**Артефакты:** матрица прав [`docs/role-matrix.md`](role-matrix.md), таблица приёмки [`docs/acceptance-check.md`](acceptance-check.md), отчёт [`lab-11.md`](reports/lab-11.md) и скриншот [`lab-11-xss-safe.png`](reports/img/lab-11-xss-safe.png).

---

## 7. Поставка и вывод

Проект полностью воспроизводим на локальном стенде по корневому [`README.md`](../README.md) (развёртывание БД, миграции `dotnet ef database update`, настройка `user-secrets`, запуск API на `:5000` и Vue на `:5173`, сквозной сценарий). Все 3 обязательных критерия приёмки из ЛР1 выполнены, проверены позитивными и негативными тестами и подтверждены на сквозном стенде.

**Что сознательно не вошло в семестр (запас под ВКР):**
1. Автоматический контроль SLA и эскалация просроченных обращений декану;
2. Интеграция с личным кабинетом КГЭУ / ЕСИА (Госуслуги) и «1С:Университет ПРОФ»;
3. Аналитические дашборды руководства и прикрепление файлов со сканами/ЭЦП;
4. Уведомления через официального Telegram-бота, SMS и пагинация/real-time обновления (подробнее см. [`docs/known-defects.md`](known-defects.md) и [`docs/project-proposal.md`](project-proposal.md)).

**Артефакты:** [`README.md`](../README.md), [`docs/known-defects.md`](known-defects.md), [`docs/predefense-check.md`](predefense-check.md), отчёты [`lab-12.md`](reports/lab-12.md), [`lab-13.md`](reports/lab-13.md), теги фиксации в Git (`lr1`–`lr13`).

---

## Приложение А. Таблица трассировки (кратко)

| Критерий ЛР1 | Где в UI | Запрос API | Где в БД |
|---|---|---|---|
| 1. Создать | Экран `/new` ([`AppealNew.vue`](../frontend/src/pages/AppealNew.vue)): выбор услуги из списка, ввод темы и описания | `POST /api/appeals` → `201 Created` (Bearer `Student`) | Таблица `appeals`: новая строка с авто-`id`, `number`, `status = 'New'`, `created_by_user_id` |
| 2. Назначить | Экран `/` ([`AppealList.vue`](../frontend/src/pages/AppealList.vue), [`AppealTable.vue`](../frontend/src/components/AppealTable.vue)): выбор сотрудника и кнопка «Назначить» | `PATCH /api/appeals/{id}/assignee` → `200 OK` (Bearer `ViceDean`) | Таблица `appeals`: обновлено `assignee_user_id`, статус остаётся `'New'` |
| 3. В работу | Экран `/` ([`AppealTable.vue`](../frontend/src/components/AppealTable.vue)): кнопка «В работу» у закреплённой строки | `PATCH /api/appeals/{id}/status` (`{"status":"InProgress"}`) → `200 OK` (Bearer назначенного `Staff`) | Таблица `appeals`: `status = 'InProgress'`, обновлено `updated_at` |

---

## Приложение Б. Словарь своей темы

| Термин на курсе | Значение в проекте («Обращения в деканат ИЦТЭ КГЭУ») |
|-----------------|--------------------------------------------------------|
| Главный объект и путь API | Обращение студента (`Appeal`), `/api/appeals` |
| Справочник и поле-ссылка | Категория услуги деканата (`ServiceType`, таблица `service_types`), `serviceTypeId` (`service_type_id`) |
| Кто создаёт | Студент (`Student`) |
| Кого назначают | Сотрудник деканата (`Staff`) |
| Кто назначает / смотрит сводку | Заместитель декана (`ViceDean`) |
| Статус «новая» | `New` («Поступило») |
| Статус «в работе» | `InProgress` («В обработке») |
| Статус «закрыта» | `Closed` («Исполнено») |
| Статус «отменена» | `Cancelled` («Отклонено») |
| Заголовок и описание | `title` (5–80 символов), `description` (10–500 символов) |
| Машинный и человеческий ключи | `id` (`integer` PK), `number` (`ОБР-<год>-<id>`) |
