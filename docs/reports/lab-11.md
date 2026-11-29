# Отчёт по лабораторной работе №11
## Тема: «Вход и доступ (аутентификация, роли, хэши паролей и защита от XSS)»

- **Дисциплина:** РИС и Web (Б1.В.ДЭ.01.02.02)
- **Вуз:** Казанский государственный энергетический университет (КГЭУ) · ИЦТЭ
- **Студент:** Югин Артем
- **Группа:** ТРИС-2-23
- **Тема №9:** «Обращения в деканат» («Электронная приёмная деканата ИЦТЭ КГЭУ»)
- **Выбранный способ входа:** **JWT (Bearer)** в заголовке `Authorization`

---

## 1. Цель работы
Закрыть неавторизованный доступ к API (`401 Unauthorized`), перевести хранение паролей в PostgreSQL на криптографические хэши с солью (`PasswordHasher<User>`), реализовать ролевую авторизацию и проверку владельца записи на сервере (`403 Forbidden`), подключить экран `/login` во Vue-клиенте и подтвердить безопасный вывод пользовательского текста (защиту от XSS).

---

## 2. Хранение паролей и схема БД

- В модель [User.cs](../../backend/Models/User.cs) и таблицу `users` ([schema.sql](../../db/schema.sql), [AppDbContext.cs](../../backend/Data/AppDbContext.cs)) добавлен столбец `password_hash varchar(500) NOT NULL`.
- Создана и применена миграция EF Core `20261129002049_AddUserPasswordHash`.
- Для 5 учебных пользователей (`Student`, `ViceDean`, `Staff`) пароли захешированы с помощью `PasswordHasher<User>` (PBKDF2-HMAC-SHA512 с уникальной солью для каждой записи).

**Фактическая проверка таблицы `users` в PostgreSQL (`psql`):**
```text
 id |        email        |   role   |          hash_prefix           | hash_len 
----+---------------------+----------+--------------------------------+----------
  1 | artem.yugin@kgeu.ru | Student  | AQAAAAIAAYagAAAAENSesmpgVrTtig |       84
  2 | sokolova.es@kgeu.ru | Staff    | AQAAAAIAAYagAAAAEPymA5V1Lt6kxK |       84
  3 | galeev.mr@kgeu.ru   | ViceDean | AQAAAAIAAYagAAAAEGs/NxcRE6P3v1 |       84
  4 | safina.ai@kgeu.ru   | Student  | AQAAAAIAAYagAAAAEPEITn+GjIej7t |       84
  5 | petrov.da@kgeu.ru   | Staff    | AQAAAAIAAYagAAAAEDrHJNJxfaHH0k |       84
(5 rows)
```

---

## 3. Аутентификация, роли и проверка владельца

- Реализован контроллер [AuthController.cs](../../backend/Controllers/AuthController.cs) (`POST /api/auth/login` и `GET /api/auth/me`) и сервис выпуска токенов [JwtTokenService.cs](../../backend/Auth/JwtTokenService.cs).
- Ключ подписи `Jwt:Key` задаётся локально через `dotnet user-secrets` и отсутствует в Git.
- Контроллер [AppealsController.cs](../../backend/Controllers/AppealsController.cs) защищён атрибутом `[Authorize]`; идентификатор пользователя берётся исключительно из JWT (`ClaimTypes.NameIdentifier`), без доверия заголовкам клиента:
  - `POST /api/appeals` — `[Authorize(Roles = "Student")]`;
  - `PATCH /api/appeals/{id}/assignee` — `[Authorize(Roles = "ViceDean")]`;
  - `PATCH /api/appeals/{id}/status` — `[Authorize(Roles = "Staff")]` и проверка в `AppealService.UpdateStatusAsync` ([AppealService.cs](../../backend/Services/AppealService.cs)): `!appeal.AssigneeUserId.HasValue || appeal.AssigneeUserId.Value != actorUserId` → `403 Forbidden`.
- Полная таблица прав приведена в [role-matrix.md](../role-matrix.md).

**Фактические результаты HTTP-проверок (`http://localhost:5000`):**

| Проверка | Ожидание | Фактический код |
|----------|----------|-----------------|
| `GET /api/appeals` без токена | `401` | `401` |
| `POST /api/appeals` без токена | `401` | `401` |
| `GET /api/appeals` с испорченным токеном | `401` | `401` |
| `POST /api/auth/login` с неверным паролем | `401` | `401` |
| `POST /api/auth/login` (верные логин/пароль всех ролей) | `200` + JWT | `200` |
| `POST /api/appeals` под `Staff` или `ViceDean` | `403` | `403` |
| `POST /api/appeals` под `Student` | `201` | `201` (`id=3`, `ОБР-2026-0003`) |
| `PATCH .../assignee` под `Student` или `Staff` | `403` | `403` |
| `PATCH .../assignee` под `ViceDean` (на `id=2`) | `200` | `200` |
| `PATCH .../status` под `Student` или `ViceDean` | `403` | `403` |
| `PATCH .../status` чужим исполнителем (`Staff id=5` на запись `id=2`) | `403` | `403` |
| `PATCH .../status` назначенным исполнителем (`Staff id=2`) | `200` | `200` |

---

## 4. Клиент Vue и проверка защиты от XSS

- Модуль [appeals.js](../../frontend/src/api/appeals.js) переключён на реальный API (`USE_MOCK = false`) и прикладывает заголовок `Authorization: Bearer <token>` из [authStore.js](../../frontend/src/authStore.js).
- Экран [Login.vue](../../frontend/src/pages/Login.vue) отправляет `POST /api/auth/login`, сохраняет сессию и перенаправляет на `/`. В [AppHeader.vue](../../frontend/src/components/AppHeader.vue) отображается текущий пользователь, роль и кнопка выхода.
- На странице `/` без входа отображается сообщение о `401` и ссылка на `/login`.
- После входа под `artem.yugin@kgeu.ru` на странице `/new` создано обращение `ОБР-2026-0004` с описанием `<script>alert(1)</script> — безопасный вывод текстом`. В [AppealTable.vue](../../frontend/src/components/AppealTable.vue) поле выводится через `{{ item.description }}` без `v-html`: скрипт отображается как обычный текст, окно `alert` не появляется.

![Безопасный текстовый вывод `<script>alert(1)</script>` на экране списка после входа](img/lab-11-xss-safe.png)

---

## 5. Проверка секретов в Git

- В `appsettings.json` и `appsettings.Development.json.example` хранятся только пустой ключ / шаблон `CHANGE_ME...`; строка подключения PostgreSQL и `Jwt:Key` заданы через `dotnet user-secrets`.
- Проверка `git grep` подтвердила отсутствие секрета `Jwt:Key` и реального пароля БД в отслеживаемых файлах.

---

## 6. Чеклист перед сдачей

| Проверка | Статус |
|----------|--------|
| Выбран один способ входа (`JWT Bearer`), выбор зафиксирован в `README.md` | да |
| Пароли в PostgreSQL хранятся как хэш с солью (`PasswordHasher<User>`), не Base64 и не открытый текст | да |
| Матрица «роль × действие» размещена в `docs/role-matrix.md` с ролями проекта | да |
| `POST` без входа возвращает `401`, неподходящая роль и чужой исполнитель — `403` | да |
| Экран `/login` во Vue подключён к `POST /api/auth/login` и передаёт `Bearer` токен | да |
| Строка `<script>alert(1)</script>` в описании выводится текстом на экране без `alert` | да |
| Секреты БД и подписи JWT отсутствуют в Git | да |

---

## 7. Ответы на контрольные вопросы защиты

1. **Почему Base64 не является защитой паролей?**  
   *Ответ:* Base64 — это обратимое кодирование байтов в текстовый вид без ключа и соли, его можно декодировать одной командой. Для паролей нужен односторонний медленный криптографический хэш с уникальной случайной солью (PBKDF2 в `PasswordHasher<User>`), который нельзя «расшифровать» обратно.

2. **Чем `401 Unauthorized` отличается от `403 Forbidden`?**  
   *Ответ:* `401` означает, что сервер не установил личность пользователя (нет токена, токен повреждён/просрочен или неверные логин/пароль при входе). `403` означает, что личность подтверждена, но прав на операцию недостаточно (роль не подходит или сотрудник обращается к чужой записи).

3. **Где именно в коде проверяется чужой `id` / владелец записи?**  
   *Ответ:* Во-первых, идентификатор текущего пользователя берётся только из клеймов проверенного JWT (`ClaimTypes.NameIdentifier` в `AppealsController.TryGetCurrentUserId`). Во-вторых, в `AppealService.UpdateStatusAsync` проверяется `!appeal.AssigneeUserId.HasValue || appeal.AssigneeUserId.Value != actorUserId` (возвращает `Forbidden` → `403`), а в `AppealsController.GetById` для роли `Student` проверяется `appeal.CreatedByUserId != currentUserId` (`403`).
