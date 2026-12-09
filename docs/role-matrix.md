# Матрица ролей и прав доступа (ЛР11)

- **Студент:** Югин Артем
- **Группа:** ТРИС-2-23
- **Тема №9:** «Обращения в деканат» («Электронная приёмная деканата ИЦТЭ КГЭУ»)
- **Способ аутентификации:** JWT Bearer в заголовке `Authorization: Bearer <token>` (без смешивания с cookie).

---

## Учебные учётные записи

Пароли в базе данных PostgreSQL (`users.password_hash`) хранятся исключительно в виде криптографического хэша `PasswordHasher<User>` (PBKDF2-HMAC-SHA512 с уникальной солью). Открытые пароли ниже относятся только к локальному учебному стенду.

| ID | Логин (`email`) | Роль | Назначение в процессе | Учебный пароль |
|:--:|-----------------|------|-----------------------|----------------|
| `1` | `artem.yugin@kgeu.ru` | `Student` | Создаёт обращения, просматривает свои обращения | `StudentPass123!` |
| `4` | `safina.ai@kgeu.ru` | `Student` | Второй студент (проверка изоляции своих обращений) | `StudentPass123!` |
| `3` | `galeev.mr@kgeu.ru` | `ViceDean` | Заместитель декана: просматривает реестр, назначает исполнителя | `ViceDeanPass123!` |
| `2` | `sokolova.es@kgeu.ru` | `Staff` | Сотрудник деканата №1: меняет статус назначенных себе обращений | `StaffPass123!` |
| `5` | `petrov.da@kgeu.ru` | `Staff` | Сотрудник деканата №2 (проверка отказа `403` на чужом обращении) | `StaffPass123!` |

---

## Матрица «роль × действие»

Роли соответствуют ТЗ из [lab-01-requirements.md](lab-01-requirements.md) и схеме БД из [schema.sql](../db/schema.sql):

| Действие и маршрут API | `Student` (Студент) | `ViceDean` (Зам. декана) | `Staff` (Сотрудник) | Гость (без JWT) |
|------------------------|:-------------------:|:------------------------:|:-------------------:|:---------------:|
| `POST /api/auth/login` (вход) | да → `200` | да → `200` | да → `200` | да → `200` (при верных данных) / `401` |
| `GET /api/appeals` (список) | да → `200` (только свои, `?myOnly=true`) | да → `200` (все) | да → `200` (все или `?assignedToMe=true`) | нет → `401` |
| `GET /api/appeals/{id}` (карточка) | да (свои) / нет → `403` (чужие) | да → `200` | да → `200` | нет → `401` |
| `POST /api/appeals` (создать) | **да** → `201` | нет → `403` | нет → `403` | нет → `401` |
| `PATCH /api/appeals/{id}/assignee` (назначить, из `New`) | нет → `403` | **да** → `200` (для `New`, иначе `409`) | нет → `403` | нет → `401` |
| `PATCH /api/appeals/{id}/status` (`InProgress` / `Closed`) | нет → `403` | нет → `403` | **да**, если `assigneeUserId == userId` → `200` | нет → `401` |
| `PATCH /api/appeals/{id}/status` (`Cancelled`, ФТ-12) | нет → `403` | **да** → `200` | **да**, если `assigneeUserId == userId` → `200` | нет → `401` |
| `PATCH /api/appeals/{id}/status` (чужое/неназначенное) | нет → `403` | — (отмена доступна `ViceDean`) | **нет** → `403` | нет → `401` |

---

## Реализация проверок в коде

1. **Аутентификация и защита входа (`401`, `429`):** логика входа вынесена в сервис [AuthService.cs](../backend/Services/AuthService.cs) (`IAuthService`) с защитой от timing-перебора через `DummyHash` и логированием неудачных попыток входа; на `POST /api/auth/login` подключён rate limiter `"login"` (5 попыток/мин по IP → `429 Too Many Requests`); все маршруты [AppealsController.cs](../backend/Controllers/AppealsController.cs) закрыты `[Authorize]` с JWT Bearer.
2. **Ролевые ограничения (`403 Forbidden`):** `[Authorize(Roles = "Student")]` на `Create`, `[Authorize(Roles = "ViceDean")]` на `Assign` (только для `New`), `[Authorize(Roles = "Staff,ViceDean")]` на `UpdateStatus` (`ViceDean` разрешён только перевод в `Cancelled` по ФТ-12, попытка поставить `InProgress`/`Closed` → `403`).
3. **Защита от доступа к чужому объекту (`403 Forbidden`) и фильтры:**
   - в `AppealService.UpdateStatusAsync` ([AppealService.cs](../backend/Services/AppealService.cs)) для роли `Staff` проверяется `!appeal.AssigneeUserId.HasValue || appeal.AssigneeUserId.Value != actorUserId` → `AppealOperationStatus.Forbidden` (`403`);
   - в `AppealsController.GetAll` поддерживается `?assignedToMe=true` для `Staff` (фильтрация по `assignee_user_id`), а для `Student` фильтрация по `created_by_user_id` применяется автоматически; в `AppealsController.GetById` при роли `Student` проверяется `appeal.CreatedByUserId != currentUserId` → `403`.
4. **Защита от XSS во фронтенде:** вывод `{{ item.description }}` в [AppealTable.vue](../frontend/src/components/AppealTable.vue) выполняется обычной текстовой интерполяцией Vue без `v-html`.
