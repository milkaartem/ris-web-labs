# Информационная система учёта обращений студентов в деканат («Электронный деканат ИЦТЭ КГЭУ»)

Учебный проект по дисциплине **«РИС и Web»** (Б1.В.ДЭ.01.02.02).  
Казанский государственный энергетический университет (КГЭУ) · Инженеры/бакалавры · 2026/2027 учебный год.

- **Студент:** Югин Артем
- **Группа:** ТРИС-2-23
- **Тема №9:** «Обращения в деканат» («Электронная приёмная деканата ИЦТЭ КГЭУ»)
- **Статус темы:** **утверждено** (преподаватель принял на защите ЛР1)
- **Стек технологий:** Vue 3 + ASP.NET Core + PostgreSQL

---

## Описание проекта

Система предназначена для цифровизации процесса подачи, распределения и обработки официальных обращений и заявлений студентов деканатом Института цифровых технологий и экономики (ИЦТЭ) КГЭУ.

### Основные сущности и процесс:
1. **Студент** формирует обращение по конкретной академической услуге из справочника (заказ справки об обучении, перевод, задолженности, стипендия).
2. **Заместитель декана** распределяет поступившие обращения и назначает ответственного сотрудника деканата отдельным действием (`PATCH /api/appeals/{id}/assignee`).
3. **Сотрудник деканата** принимает закреплённое за ним обращение в работу (`InProgress`) и после решения переводит в статус `Closed` либо `Cancelled` (`PATCH /api/appeals/{id}/status`).

---

## Стек и версии

- **Frontend:** Node.js (LTS), Vue 3 (`^3.5.46`), `vue-router` (`^5.5.3`), Vite (`^8.4.0`), порт `5173`.
- **Backend:** .NET 8 SDK (`net8.0`), ASP.NET Core 8 Web API, EF Core 8 (`8.0.11`), JWT Bearer (`8.0.11`), порт `5000`.
- **Database:** PostgreSQL 16 (стандартный порт `5432`; локальный Docker-стенд может пробрасываться на `5433`/`5434`).

---

## Запуск клиентского приложения (Frontend)

Для запуска клиентской части требуется установленный **Node.js (LTS)**.

```bash
cd frontend
copy .env.example .env    # для Windows (или cp .env.example .env)
npm install
npm run dev
```

После запуска открыть адрес Vite, обычно `http://localhost:5173`.
Переменные `VITE_API_BASE_URL=http://localhost:5000` и `VITE_USE_MOCK=false` задаются в локальном `frontend/.env` (файл исключён из Git; шаблон лежит в `frontend/.env.example`).  
На сервере CORS явно разрешён только для origin `http://localhost:5173` (`http://127.0.0.1:5173`).

Доступные маршруты клиента (`vue-router`):
- `http://localhost:5173/` — список обращений;
- `http://localhost:5173/new` — форма создания нового обращения;
- `http://localhost:5173/login` — вход в систему.

---

## Запуск серверного приложения (Backend)

Для запуска серверной части требуется установленный **.NET 8 SDK**, инструмент `dotnet-ef` и запущенный **PostgreSQL**.

```bash
cd backend
dotnet restore

# Настройка строки подключения и секрета JWT локально вне Git
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=course_appeals;Username=postgres;Password=ВАШ_ПАРОЛЬ"
dotnet user-secrets set "Jwt:Key" "ВАШ_СЛУЧАЙНЫЙ_СЕКРЕТ_МИНИМУМ_32_СИМВОЛА"

# Применение миграций EF Core к базе данных
dotnet ef database update

dotnet run
```

Пример структуры локальной конфигурации без секретов приведён в [`backend/appsettings.Development.json.example`](backend/appsettings.Development.json.example).

**Способ аутентификации (ЛР11):** выбран **JWT (Bearer)** в заголовке `Authorization: Bearer <token>` (без смешивания с cookie).  
Пароли в таблице `users` хранятся в PostgreSQL исключительно в виде хэша `PasswordHasher<User>` (PBKDF2 с солью).

Учебные учётные записи локального стенда (используются только в учебном контуре):
- `artem.yugin@kgeu.ru` (`Student`) — пароль `StudentPass123!`
- `galeev.mr@kgeu.ru` (`ViceDean`) — пароль `ViceDeanPass123!`
- `sokolova.es@kgeu.ru` (`Staff` №1) — пароль `StaffPass123!`
- `petrov.da@kgeu.ru` (`Staff` №2) — пароль `StaffPass123!`

Основные адреса в режиме `Development`:
- API: `http://localhost:5000`
- Swagger: `http://localhost:5000/swagger` (или `http://localhost:5000/swagger/index.html`)
- Проверка живости процесса: `GET http://localhost:5000/health` (`200`, `ok`)
- Сведения о приложении и среде: `GET http://localhost:5000/info`
- Вход и профиль:
  - `POST /api/auth/login` (логин/пароль → JWT Bearer или `401`; действует rate limit `5` попыток/мин по IP → `429`)
  - `GET /api/auth/me` (данные текущего пользователя по JWT)
- Справочники:
  - `GET /api/service-types` (активные категории академических услуг, `[Authorize]`)
  - `GET /api/users/staff` (список сотрудников деканата для назначения, `[Authorize(Roles = "ViceDean")]`)
- Маршруты обращений (требуют заголовок `Authorization: Bearer <token>`, без входа возвращают `401`):
  - `GET /api/appeals` (список: `Student` видит только свои; `ViceDean` и `Staff` — все, для `Staff` доступен `?assignedToMe=true`)
  - `GET /api/appeals/{id}` (одна карточка, `404` если нет, `403` при чужой записи у `Student`)
  - `POST /api/appeals` (создание только ролью `Student`, `201` / `400` / `401` / `403` / `409`)
  - `PATCH /api/appeals/{id}/assignee` (назначение исполнителя только ролью `ViceDean` и только для статуса `New`, `200` / `400` / `401` / `403` / `404` / `409`)
  - `PATCH /api/appeals/{id}/status` (`Staff` для назначенных себе обращений → `InProgress` / `Closed` / `Cancelled`; `ViceDean` → только `Cancelled` по ФТ-12; чужой исполнитель или неразрешённый статус для роли → `403`)

**Соглашения для работы с API:**
- Данные обращений, категорий и пользователей сохраняются в PostgreSQL через EF Core (`AppDbContext`) и остаются в базе после перезапуска сервера (`Ctrl+C` $\to$ `dotnet run`).
- Идентификатор и роль пользователя извлекаются на сервере из подписанного JWT; подробная таблица прав приведена в [`docs/role-matrix.md`](docs/role-matrix.md).
- Для учебного воспроизведения `500` в среде `Development` можно передать заголовок `X-Simulate-Error: true` на `POST /api/appeals`.
- Для проверки запросов импортируйте коллекцию [`docs/api-collection/appeals.postman_collection.json`](docs/api-collection/appeals.postman_collection.json) в Postman или Insomnia (базовый URL: `http://localhost:5000`).

---

## Проверка сквозного сценария (один `id` в UI, Network и PostgreSQL)

Подробная таблица соответствия трём критериям ЛР1 приведена в [`docs/acceptance-check.md`](docs/acceptance-check.md), список известных ограничений — в [`docs/known-defects.md`](docs/known-defects.md).

1. Запустите PostgreSQL, выполните `cd backend && dotnet ef database update` и `dotnet run` (API на `http://localhost:5000`).
2. Во втором терминале выполните `cd frontend && npm install && npm run dev` (UI на `http://localhost:5173`, `VITE_USE_MOCK=false`).
3. Откройте `http://localhost:5173/login`, войдите под студентом (`artem.yugin@kgeu.ru` / `StudentPass123!`), перейдите на `/new`, выберите категорию из справочника и создайте обращение; в DevTools → **Network** убедитесь в `POST http://localhost:5000/api/appeals` → `201` и запомните `id` и `number`.
4. Нажмите «Выйти», войдите под замдекана (`galeev.mr@kgeu.ru` / `ViceDeanPass123!`), на `/` выберите сотрудника `Соколова Елена Сергеевна` для того же `id` и нажмите «Назначить» (`PATCH .../assignee` → `200`).
5. Нажмите «Выйти», войдите под сотрудником (`sokolova.es@kgeu.ru` / `StaffPass123!`) и нажмите «В работу» у того же `id` (`PATCH .../status` → `200`, статус `InProgress`).
6. Проверьте ту же запись в PostgreSQL (`SELECT id, number, title, status, assignee_user_id FROM appeals WHERE id = <id>;`), перезапустите `dotnet run` и обновите страницу `/` — запись с тем же `id` остаётся в статусе `InProgress`.

---

## База данных (PostgreSQL)

Для работы со схемой и учебными данными требуется установленный **PostgreSQL** (`psql` или pgAdmin).  

```bash
# Создание отдельной учебной базы данных
createdb -U postgres course_appeals

# Создание таблиц, ограничений и индексов
psql -U postgres -d course_appeals -f db/schema.sql

# Заполнение учебными данными (4 категории, 5 пользователей, все 4 статуса)
psql -U postgres -d course_appeals -f db/seed.sql

# Выполнение обязательных выборок (фильтр, JOIN, GROUP BY)
psql -U postgres -d course_appeals -f db/queries.sql
```

Для повторного прогона схемы файл `db/schema.sql` в начале пересоздаёт только учебные таблицы.

---

## Структура репозитория и документации

```text
.
├── README.md                      # Данное описание проекта и команды запуска
├── .gitignore                     # Исключения (node_modules/, dist/, .env и др.)
├── docs/
│   ├── project-proposal.md        # [ЛР1] Заявка на тему и самопроверка по 12 критериям
│   ├── lab-01-requirements.md     # [ЛР1] Техническое задание (ТЗ) на разработку системы
│   ├── architecture.md            # [ЛР2] Трёхузловая архитектурная схема и описание взаимодействия
│   ├── data-model.md              # [ЛР2] ER-диаграмма, словарь терминов, ключи (PK, FK) и проверка 3НФ
│   ├── api-contract.md            # [ЛР2] Спецификация REST API (2 независимых PATCH, JSON-примеры)
│   ├── requirements-matrix.md     # [ЛР2] Трассировочная матрица критериев ЛР1 к модели и API
│   ├── role-matrix.md             # [ЛР11] Матрица ролей, учебные учётки и правила 401/403
│   ├── acceptance-check.md        # [ЛР12] Таблица 3 критериев приёмки (UI / Network / SQL)
│   ├── known-defects.md           # [ЛР12] Список известных дефектов и ограничений
│   ├── predefense-check.md        # [ЛР13] Карточки дефектов, повтор критериев и план демо на 7 мин
│   ├── kursovaya-zapiska.md       # [ЛР13] Пояснительная записка курсовой работы с отсылкой на файлы
│   ├── api-collection/
│   │   └── appeals.postman_collection.json # [ЛР8, ЛР11] Коллекция Postman / Insomnia (JWT)
│   └── reports/
│       ├── lab-02.md              # [ЛР2] Отчёт по лабораторной работе №2 и ответы на вопросы защиты
│       ├── lab-03.md              # [ЛР3] Отчёт по лабораторной работе №3 и чеклист семантики
│       ├── lab-04.md              # [ЛР4] Отчёт по лабораторной работе №4 (компоненты и маршруты)
│       ├── lab-05.md              # [ЛР5] Отчёт по лабораторной работе №5 (успех, отказ, F5)
│       ├── lab-06.md              # [ЛР6] Отчёт по лабораторной работе №6 (API, mock и 3 отказа)
│       ├── lab-07.md              # [ЛР7] Отчёт по лабораторной работе №7 (каркас Web API и DI)
│       ├── lab-08.md              # [ЛР8] Отчёт по лабораторной работе №8 (REST, валидация и лог)
│       ├── lab-09.md              # [ЛР9] Отчёт по лабораторной работе №9 (PostgreSQL и SQL)
│       ├── lab-10.md              # [ЛР10] Отчёт по лабораторной работе №10 (EF Core и миграции)
│       ├── lab-11.md              # [ЛР11] Отчёт по лабораторной работе №11 (JWT, роли, хэши, XSS)
│       ├── lab-12.md              # [ЛР12] Отчёт по лабораторной работе №12 (сквозная сборка)
│       └── lab-13.md              # [ЛР13] Отчёт по лабораторной работе №13 (предзащита)
├── db/                            # [ЛР9] SQL-схема, тестовые данные и выборки для PostgreSQL
│   ├── schema.sql                 # Таблицы service_types, users, appeals; PK, FK, CHECK, индексы
│   ├── seed.sql                   # Учебные данные (все 4 статуса, PBKDF2-хэши паролей)
│   └── queries.sql                # Фильтрация, сортировка, JOIN, GROUP BY и пример проверки CHECK
├── backend/                       # [ЛР7–ЛР13] Сервер на ASP.NET Core 8 Web API + EF Core (порт 5000)
│   ├── backend.csproj
│   ├── Program.cs                 # AppDbContext, JWT Bearer, RateLimiter, ProblemDetails, CORS, Swagger
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   ├── appsettings.Development.json.example # Шаблон конфигурации без секретов БД и JWT
│   ├── Properties/
│   │   └── launchSettings.json    # Профиль http://localhost:5000
│   ├── Infrastructure/
│   │   └── GlobalExceptionHandler.cs # Глобальный перехват исключений без утечки стека
│   ├── Auth/
│   │   ├── JwtOptions.cs          # Настройки JWT из user-secrets
│   │   ├── LoginDtos.cs           # Запрос и ответ входа
│   │   └── JwtTokenService.cs     # Выпуск подписанных JWT-токенов
│   ├── Controllers/
│   │   ├── AuthController.cs      # Эндпоинты /api/auth/login (RateLimit) и /api/auth/me
│   │   ├── AppealsController.cs   # Защищённые эндпоинты /api/appeals
│   │   ├── ServiceTypesController.cs # [ЛР12] Справочник услуг GET /api/service-types
│   │   └── UsersController.cs     # [ЛР12] Список сотрудников GET /api/users/staff
│   ├── Dtos/
│   │   ├── CreateAppealRequest.cs
│   │   ├── AssignAppealRequest.cs
│   │   ├── UpdateAppealStatusRequest.cs
│   │   └── AppealResponse.cs
│   ├── Models/
│   │   ├── Enums.cs               # Типизированные перечисления UserRole и AppealStatus
│   │   ├── Appeal.cs              # Сущность обращения
│   │   ├── ServiceType.cs         # Справочник услуг деканата
│   │   └── User.cs                # Сущность пользователя (с PasswordHash)
│   ├── Services/
│   │   ├── IAuthService.cs        # Контракт сервиса аутентификации
│   │   ├── AuthService.cs         # Вход, DummyHash (anti-timing) и лог неудачных попыток
│   │   ├── IAppealService.cs      # Асинхронный контракт сервиса
│   │   └── AppealService.cs       # Правила процесса, проверка владельца и работа с IAppealStore
│   ├── Data/
│   │   ├── IAppealStore.cs        # Абстракция хранилища между сервисом и DbContext
│   │   ├── EfAppealStore.cs       # Реализация с SQL-проекциями в DTO
│   │   └── AppDbContext.cs        # DbContext, маппинг snake_case, CHECK, индексы, seed
│   └── Migrations/                # [ЛР10–ЛР11] Миграции EF Core и снимок модели
└── frontend/                      # [ЛР3–ЛР13] Клиентский SPA на Vue 3 + Vite + vue-router (JS)
    ├── .env.example               # Пример конфигурации VITE_API_BASE_URL=http://localhost:5000
    ├── index.html
    ├── package.json
    ├── package-lock.json
    ├── vite.config.js
    ├── public/
    └── src/
        ├── main.js
        ├── style.css
        ├── App.vue                # AppHeader + router-view
        ├── authStore.js           # Хранение JWT-сессии и роли в localStorage
        ├── router.js              # Маршруты /, /new, /login
        ├── appealsStore.js        # Общее реактивное состояние списка
        ├── api/
        │   ├── appeals.js         # Клиент API (loginUser, getAppeals, createAppeal с Bearer)
        │   └── mockAppeals.js     # Учебный mock-сервер (задержка 500 мс, 200/201/400/500)
        ├── components/
        │   ├── AppHeader.vue      # Шапка с профилем, кнопкой выхода и <router-link>
        │   └── AppealTable.vue    # Таблица (безопасный текстовый вывод {{ item.description }})
        └── pages/
            ├── AppealList.vue     # Страница / (loading | empty | data | error, обработка 401)
            ├── AppealNew.vue      # Страница /new (submit, disabled, обработка 400/401/403/500)
            └── Login.vue          # Страница /login (реальный вход POST /api/auth/login)
```

---

## Статус выполнения лабораторных работ

| Лабораторная работа | Название | Статус | Документы / Код | Фиксация в Git |
|:-------------------:|:---------|:------:|:----------------|:---------------|
| **ЛР 1** | Анализ, требования и выбор темы | **Принято** | [`project-proposal.md`](docs/project-proposal.md), [`lab-01-requirements.md`](docs/lab-01-requirements.md) | [`lr1`](https://github.com/milkaartem/ris-web-labs/tree/lr1) (`b8b142b`) |
| **ЛР 2** | Архитектура и модель данных | **Принято** | [`architecture.md`](docs/architecture.md), [`data-model.md`](docs/data-model.md), [`api-contract.md`](docs/api-contract.md), [`requirements-matrix.md`](docs/requirements-matrix.md), [`lab-02.md`](docs/reports/lab-02.md) | [`lr2`](https://github.com/milkaartem/ris-web-labs/tree/lr2) (`8f97e50`) |
| **ЛР 3** | Vue: каркас и три экрана | **Принято** | [`frontend/`](frontend/), [`lab-03.md`](docs/reports/lab-03.md) | [`lr3`](https://github.com/milkaartem/ris-web-labs/tree/lr3) (`75a2280`) |
| **ЛР 4** | Vue: компоненты и маршруты | **Принято** | [`frontend/src/`](frontend/src/), [`lab-04.md`](docs/reports/lab-04.md) | [`lr4`](https://github.com/milkaartem/ris-web-labs/tree/lr4) (`c0c70c0`) |
| **ЛР 5** | Vue: форма и список в памяти | **Принято** | [`appealsStore.js`](frontend/src/appealsStore.js), [`AppealNew.vue`](frontend/src/pages/AppealNew.vue), [`lab-05.md`](docs/reports/lab-05.md) | [`lr5`](https://github.com/milkaartem/ris-web-labs/tree/lr5) (`d620e2f`) |
| **ЛР 6** | Vue: клиент API и mock | **Принято** | [`api/appeals.js`](frontend/src/api/appeals.js), [`api/mockAppeals.js`](frontend/src/api/mockAppeals.js), [`lab-06.md`](docs/reports/lab-06.md) | [`lr6`](https://github.com/milkaartem/ris-web-labs/tree/lr6) (`21d4e08`) |
| **ЛР 7** | Каркас Web API (ASP.NET Core) | **Принято** | [`backend/`](backend/), [`lab-07.md`](docs/reports/lab-07.md) | [`lr7`](https://github.com/milkaartem/ris-web-labs/tree/lr7) (`dc26a3a`) |
| **ЛР 8** | REST: заявки и валидация | **Принято** | [`AppealsController.cs`](backend/Controllers/AppealsController.cs), [`appeals.postman_collection.json`](docs/api-collection/appeals.postman_collection.json), [`lab-08.md`](docs/reports/lab-08.md) | [`lr8`](https://github.com/milkaartem/ris-web-labs/tree/lr8) (`109a3bd`) |
| **ЛР 9** | PostgreSQL и SQL | **Принято** | [`db/`](db/), [`lab-09.md`](docs/reports/lab-09.md) | [`lr9`](https://github.com/milkaartem/ris-web-labs/tree/lr9) (`41a1cc3`) |
| **ЛР 10** | EF Core и PostgreSQL | **Принято** | [`AppDbContext.cs`](backend/Data/AppDbContext.cs), [`Migrations/`](backend/Migrations/), [`lab-10.md`](docs/reports/lab-10.md) | [`lr10`](https://github.com/milkaartem/ris-web-labs/tree/lr10) (`45c2bad`) |
| **ЛР 11** | Вход и доступ (JWT, роли, XSS) | **Принято** | [`AuthController.cs`](backend/Controllers/AuthController.cs), [`role-matrix.md`](docs/role-matrix.md), [`lab-11.md`](docs/reports/lab-11.md) | [`lr11`](https://github.com/milkaartem/ris-web-labs/tree/lr11) (`bc19417`) |
| **ЛР 12** | Сквозная сборка (Vue + API + PostgreSQL) | **Принято** | [`acceptance-check.md`](docs/acceptance-check.md), [`known-defects.md`](docs/known-defects.md), [`lab-12.md`](docs/reports/lab-12.md) | [`lr12`](https://github.com/milkaartem/ris-web-labs/tree/lr12) (`d467985`) |
| **ЛР 13** | Предзащита | **Готово к сдаче** | [`predefense-check.md`](docs/predefense-check.md), [`kursovaya-zapiska.md`](docs/kursovaya-zapiska.md), [`lab-13.md`](docs/reports/lab-13.md) | [`lr13`](https://github.com/milkaartem/ris-web-labs/tree/lr13) (`main`) |

> **Примечание для проверки предыдущих работ:** исходный каркас ЛР3 (`v-if` в одном `App.vue`) зафиксирован на теге [`lr3`](https://github.com/milkaartem/ris-web-labs/tree/lr3) (`75a2280`), версия ЛР4 с роутером — на теге [`lr4`](https://github.com/milkaartem/ris-web-labs/tree/lr4) (`c0c70c0`), версия ЛР5 с локальной записью в память — на теге [`lr5`](https://github.com/milkaartem/ris-web-labs/tree/lr5) (`d620e2f`), клиент API с mock (ЛР6) — на теге [`lr6`](https://github.com/milkaartem/ris-web-labs/tree/lr6) (`21d4e08`), каркас Web API (ЛР7) — на теге [`lr7`](https://github.com/milkaartem/ris-web-labs/tree/lr7) (`dc26a3a`), REST-операции в памяти (ЛР8) — на теге [`lr8`](https://github.com/milkaartem/ris-web-labs/tree/lr8) (`109a3bd`), SQL-скрипты в `/db` (ЛР9) — на теге [`lr9`](https://github.com/milkaartem/ris-web-labs/tree/lr9) (`41a1cc3`), миграция EF Core (ЛР10) — на теге [`lr10`](https://github.com/milkaartem/ris-web-labs/tree/lr10) (`45c2bad`), аутентификация и роли (ЛР11) — на теге [`lr11`](https://github.com/milkaartem/ris-web-labs/tree/lr11) (`bc19417`), сквозная сборка (ЛР12) — на теге [`lr12`](https://github.com/milkaartem/ris-web-labs/tree/lr12) (`d467985`). В актуальной ветке `main` выполнена 13 лабораторная работа (предзащита).
