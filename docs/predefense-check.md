# Предзащита: карточки дефектов, повтор критериев и план демо (ЛР13)

- **Студент:** Югин Артем · Группа: **ТРИС-2-23**
- **Тема №9:** «Обращения в деканат» («Электронная приёмная деканата ИЦТЭ КГЭУ»)
- **Контрольный идентификатор повторного прогона:** **`id = 10` · `number = ОБР-2026-0010`**

---

## 1. Карточки выявленных и устранённых дефектов (по приоритетам)

## D-01. Ручной ввод `serviceTypeId` и несинхронная схема индексов/типов в `db/schema.sql`
- **Шаги / ожидали / получили:** При создании обращения на `/new` (приоритет критерия 1) пользователь вводил числовой `serviceTypeId` вручную вместо выбора из справочника (`GET /api/service-types`), а `db/schema.sql` расходился с миграциями EF Core по типам (`varchar(n)`) и двум FK-индексам (`created_by_user_id`, `assignee_user_id`).
- **Причина и исправление:** Добавлен контроллер [`ServiceTypesController.cs`](../backend/Controllers/ServiceTypesController.cs) (`GET /api/service-types`) и `<select>` на [`AppealNew.vue`](../frontend/src/pages/AppealNew.vue) (`d467985`); `db/schema.sql` и миграции синхронизированы (`a3914c0`, `3a4cf60`).
- **Повторная проверка:** На экране `/new` список услуг загрузился с сервера (`GET /api/service-types` → `200`); выбрана услуга «Перевод в другую группу» (`id=2`), создано новое обращение **`id = 10` (`ОБР-2026-0010`)**, зафиксировано в PostgreSQL и открылось на `/`.
- **Статус:** закрыт

## D-02. Расхождение бизнес-правил критериев (`Cancelled` для `ViceDean`, назначение только из `New`)
- **Шаги / ожидали / получили:** По ФТ-6 назначение должно работать только для статуса `New`, а по ФТ-12 замдекана должен иметь право отмены (`Cancelled`), однако `UpdateStatus` допускал только `Staff`, а `AssignAsync` разрешал переназначение в статусе `InProgress`.
- **Причина и исправление:** В [`AppealsController.cs`](../backend/Controllers/AppealsController.cs) разрешён `[Authorize(Roles = "Staff,ViceDean")]`, в [`AppealService.cs`](../backend/Services/AppealService.cs) добавлена проверка `ViceDean` только на `Cancelled`, ограничение `AssignAsync` только для `AppealStatus.New`, а также фильтр `?assignedToMe=true` (`fe6c900`).
- **Повторная проверка:** Зафиксировано повторное выполнение критерия 2 (`PATCH /api/appeals/10/assignee` → `200`, статус остался `New`) и критерия 3 (`PATCH /api/appeals/10/status` → `200`, статус `InProgress`), а также отказы `409` при попытке назначения в `InProgress` и `403` для посторонних.
- **Статус:** закрыт

## D-03. Отсутствие глобального обработчика ошибок (`500` со стеком вне `POST Create`)
- **Шаги / ожидали / получили:** При сбое БД вне метода `Create` (например, в `GET` или `PATCH`) в режиме `Development` возвращался необработанный HTML/стек вместо `ProblemDetails` без утечки внутренних деталей.
- **Причина и исправление:** Добавлен [`GlobalExceptionHandler.cs`](../backend/Infrastructure/GlobalExceptionHandler.cs) (`IExceptionHandler`), в [`Program.cs`](../backend/Program.cs) подключены `AddProblemDetails`, `UseExceptionHandler()` и `UseStatusCodePages()`, локальный `try/catch` в контроллере убран (`ba4eeff`).
- **Повторная проверка:** Тестовый сбой (`X-Simulate-Error: true`) вернул `HTTP 500` с `ProblemDetails` (`title`, `status: 500`, `traceId`) без stack trace; неавторизованный `GET` вернул структурированный `401` `ProblemDetails`.
- **Статус:** закрыт

## D-04. Устаревшая Postman-коллекция с `X-User-Id` и несоответствие формата ошибок `400`
- **Шаги / ожидали / получили:** При попытке воспроизвести сценарий из `README.md` через Postman запросы с `X-User-Id` получали `401`, а mock возвращал строки вместо массивов `ValidationProblemDetails`.
- **Причина и исправление:** Коллекция [`appeals.postman_collection.json`](api-collection/appeals.postman_collection.json) переведена на JWT Bearer (`00`–`14`), [`mockAppeals.js`](../frontend/src/api/mockAppeals.js) и [`AppealNew.vue`](../frontend/src/pages/AppealNew.vue) унифицированы под массивы `ValidationProblemDetails` (`0f4b415`).
- **Повторная проверка:** Повторно подтверждены отказы на `id = 10`: `POST /api/appeals` без токена → `401`, `PATCH /api/appeals/10/status` чужим сотрудником `petrov.da@kgeu.ru` → `403`.
- **Статус:** закрыт

## D-05. Дрейф документации в `README.md` (описание API, число seed-пользователей, дерево файлов)
- **Шаги / ожидали / получили:** В `README.md` и `architecture.md` были неточности (упоминания Pinia/Axios, порт БД, `4` вместо `5` пользователей в комментарии `seed.sql`, неполное описание ограничений маршрутов `/api/auth/login` и `/api/appeals` и актуальной структуры каталогов).
- **Причина и исправление:** Стек и порт в [`architecture.md`](architecture.md) исправлены (`0f4b415`); в [`README.md`](../README.md) актуализированы описание rate limit (`429`), `?assignedToMe=true`, `Cancelled` для `ViceDean`, `5` пользователей и актуальное дерево каталогов/файлов.
- **Повторная проверка:** Команды сборки (`dotnet build`, `npm run build`), применения миграций (`dotnet ef database update`), запуска API/UI и сквозного сценария воспроизведены без расхождений.
- **Статус:** закрыт

---

## 2. Повтор трёх критериев ЛР1 на новом `id` (`id = 10 · ОБР-2026-0010`)

| Критерий | Дано | Когда | Тогда | Факт |
|---|---|---|---|---|
| **Создать** | Принимающий (`Student`, `artem.yugin@kgeu.ru`) вошёл на `/login` | Открыл `/new`, выбрал «Перевод в другую группу» (`2`), заполнил тему и описание | `POST 201`, статус `New`, запись появилась на `/` и в БД | **Выполнено:** UI показал строку `10 \| ОБР-2026-0010 \| New`; Network: `POST /api/appeals` → `201` (`id: 10`, `ОБР-2026-0010`). |
| **Назначить** | Запись `id = 10` в статусе `New`, вошёл `ViceDean` (`galeev.mr@kgeu.ru`) | Выбрал `Соколова Елена Сергеевна` (`id=2`) в строке `id = 10` и нажал «Назначить» | `assigneeUserId = 2` сохранён, статус остался `New` | **Выполнено:** UI показал `Соколова Елена Сергеевна (id=2)` и `New`; Network: `PATCH /api/appeals/10/assignee` → `200`. |
| **В работу** | Вошёл назначенный `Staff` (`sokolova.es@kgeu.ru`) | На `/` в строке `id = 10` нажал «В работу» | Статус изменён на `InProgress`, сохраняется в БД и после рестарта | **Выполнено:** UI показал `InProgress`; Network: `PATCH /api/appeals/10/status` → `200`; `psql`: `10 \| ОБР-2026-0010 \| InProgress \| 2`; после рестарта API `GET /api/appeals/10` → `200` (`InProgress`, `assigneeUserId: 2`). |

**Негативные проверки безопасности для `id = 10`:**
- `POST http://localhost:5000/api/appeals` без токена → **`401 Unauthorized`**.
- `PATCH http://localhost:5000/api/appeals/10/status` под вторым сотрудником (`petrov.da@kgeu.ru`, `id = 5`) → **`403 Forbidden`**.

---

## 3. План демонстрации на 7 минут

### 0:00–0:30 — Контекст
- Назвать заказчика: деканат Института цифровых технологий и экономики (ИЦТЭ) КГЭУ.
- Назвать главный объект и роли: электронное обращение студента (`Appeal`, справочник `ServiceType`); роли `Student`, `ViceDean`, `Staff`.
- Озвучить сценарий показа: создание обращения студентом $\to$ назначение исполнителя замдекана $\to$ взятие в работу сотрудником на одном `id`, далее проверка защиты (`401`/`403`) и рестарта API.

### 0:30–4:30 — Основной путь (один `id`)
1. Войти на `http://localhost:5173/login` под студентом (`artem.yugin@kgeu.ru`).
2. На `/new` выбрать услугу из справочника, ввести тему/описание, нажать «Создать».
3. Показать в DevTools → Network запрос `POST /api/appeals` (`201 Created`) и зафиксировать `id` и `number`.
4. Показать эту же строку в `psql`/`pgAdmin` (`SELECT id, number, title, status, assignee_user_id FROM appeals WHERE id = <id>;`).
5. Перелогиниться под замдекана (`galeev.mr@kgeu.ru`) и назначить `Соколова Елена Сергеевна` (`PATCH .../assignee` → `200`, статус остался `New`).
6. Перелогиниться под сотрудником (`sokolova.es@kgeu.ru`) и нажать «В работу» (`PATCH .../status` → `200`, статус `InProgress`), показать обновлённую строку в PostgreSQL.

### 4:30–6:30 — Защита и сохранность
1. Выйти (или отправить запрос без заголовка `Authorization` в Swagger) на `POST /api/appeals` → показать `401 Unauthorized`.
2. Авторизоваться вторым сотрудником (`petrov.da@kgeu.ru`) и попробовать сменить статус чужого обращения → показать `403 Forbidden`.
3. Остановить `dotnet run` (`Ctrl+C`) и запустить заново; обновить список в UI (или выполнить `GET /api/appeals/<id>`) — запись с тем же `id` в статусе `InProgress` на месте.

### 6:30–7:00 — Завершение
- Назвать одно задокументированное ограничение из [`known-defects.md`](known-defects.md) (например, хранение JWT в `localStorage` учебного клиента с митигацией через `{{ ... }}` вместо `HttpOnly` cookie и отсутствие пагинации).
- Завершить выступление и перейти к ответам на вопросы.
