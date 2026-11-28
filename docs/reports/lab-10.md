# Отчёт по лабораторной работе №10
## Тема: «EF Core и PostgreSQL»

- **Дисциплина:** РИС и Web (Б1.В.ДЭ.01.02.02)
- **Вуз:** Казанский государственный энергетический университет (КГЭУ)
- **Институт:** Институт цифровых технологий и экономики (ИЦТЭ)
- **Студент:** Югин Артем
- **Группа:** ТРИС-2-23
- **Тема №9:** «Обращения в деканат» («Электронная приёмная деканата ИЦТЭ КГЭУ»)
- **Стек серверной части:** .NET 8 + ASP.NET Core Web API + EF Core 8 (`Npgsql.EntityFrameworkCore.PostgreSQL`) + PostgreSQL

---

## 1. Цель работы
Перевести хранение обращений в серверном приложении ASP.NET Core из оперативной памяти в реляционную СУБД PostgreSQL через Entity Framework Core (`AppDbContext`), создать и применить миграцию `InitialCreate`, обеспечить хранение строки подключения вне Git (`dotnet user-secrets`) и подтвердить сохранность данных после перезапуска API.

---

## 2. Соответствие моделей C# и схемы PostgreSQL

| Свойство в C# (`Appeal`) | Столбец в PostgreSQL (`appeals`) | Тип и ограничения |
|--------------------------|----------------------------------|-------------------|
| `Id` | `id` | `integer PRIMARY KEY` (`IdentityByDefaultColumn`) |
| `Number` | `number` | `character varying(40) NOT NULL UNIQUE` |
| `Title` | `title` | `character varying(80) NOT NULL` (`CHECK` 5..80) |
| `Description` | `description` | `character varying(500) NOT NULL` (`CHECK` 10..500) |
| `ServiceTypeId` | `service_type_id` | `integer NOT NULL REFERENCES service_types (id)` |
| `Status` | `status` | `character varying(20) NOT NULL` (`CHECK` `New`, `InProgress`, `Closed`, `Cancelled`) |
| `CreatedAt` | `created_at` | `timestamptz NOT NULL DEFAULT now()` |
| `UpdatedAt` | `updated_at` | `timestamptz NOT NULL DEFAULT now()` |
| `CreatedByUserId` | `created_by_user_id` | `integer NOT NULL REFERENCES users (id)` |
| `AssigneeUserId` | `assignee_user_id` | `integer NULL REFERENCES users (id)` |

---

## 3. Пара LINQ (C#) и эквивалентный SQL

**Выражение на C# (`AppealService.cs`):**
```csharp
var list = await _db.Appeals
    .AsNoTracking()
    .Where(a => a.Status == "New")
    .OrderByDescending(a => a.CreatedAt)
    .ToListAsync();
```

**Эквивалентный SQL-запрос в PostgreSQL:**
```sql
SELECT id, number, title, description, service_type_id, status,
       created_at, updated_at, created_by_user_id, assignee_user_id
FROM appeals
WHERE status = 'New'
ORDER BY created_at DESC;
```

---

## 4. Миграции и безопасность секретов

- Установлены пакеты `Microsoft.EntityFrameworkCore.Design` (`8.0.11`) и `Npgsql.EntityFrameworkCore.PostgreSQL` (`8.0.11`), а также инструмент `dotnet-ef` (`8.0.11`).
- Создана миграция `InitialCreate` (`backend/Migrations/20261128122823_InitialCreate.cs` и `AppDbContextModelSnapshot.cs`), формирующая таблицы `service_types`, `users`, `appeals`, индексы и начальные данные справочника и пользователей.
- Добавлена миграция `ChangeColumnsToVarchar` (`backend/Migrations/20261128220348_ChangeColumnsToVarchar.cs`), переводящая строковые столбцы с `text` на `character varying(n)` (включая `number`, `status` в `appeals` и поля в `service_types`, `users`) для точного соответствия `db/schema.sql`.
- Строка подключения `ConnectionStrings:Default` не хранится в отслеживаемых файлах: в `appsettings.json` указан пустой ключ, шаблон вынесен в `appsettings.Development.json.example`, а локальное значение задаётся через `dotnet user-secrets`.

---

## 5. Рестарт-тест (сохранность данных в PostgreSQL)

Выполненный сценарий проверки:
1. Запущен контейнер PostgreSQL 16 в Docker и применена миграция `dotnet ef database update` (`20261128122823_InitialCreate`).
2. Запущен API (`dotnet run` на `http://localhost:5000`); исходный `GET /api/appeals` вернул `200 OK` (`[]`).
3. Через `POST /api/appeals` создано обращение (`201 Created`): `id = 1`, `number = "ОБР-2026-0001"`, `title = "Выдача справки об обучении за 3 семестр"`, `status = "New"`.
4. Назначен исполнитель (`PATCH /api/appeals/1/assignee`, `assigneeUserId = 2` -> `200 OK`) и статус переведён в работу (`PATCH /api/appeals/1/status`, `status = "InProgress"`, `X-User-Id: 2` -> `200 OK`).
5. Сервер остановлен и запущен повторно (`dotnet run`). После перезапуска `GET /api/appeals/1` вернул `200 OK` с сохранёнными данными (`id = 1`, `number = "ОБР-2026-0001"`, `status = "InProgress"`, `assigneeUserId = 2`), а повторная проверка в PostgreSQL подтвердила наличие записи в БД:
   ```sql
   SELECT id, number, title, status, assignee_user_id
   FROM appeals
   WHERE id = 1;
   ```
   ```text
    id |    number     |                  title                  |   status   | assignee_user_id 
   ----+---------------+-----------------------------------------+------------+------------------
     1 | ОБР-2026-0001 | Выдача справки об обучении за 3 семестр | InProgress |                2
   (1 row)
   ```

   ![Проверка GET /api/Appeals/1 в Swagger после перезапуска](img/lab-10-swagger-restart.png)

---

## 6. Чеклист перед сдачей

| Проверка | Статус |
|----------|--------|
| Установлены `Microsoft.EntityFrameworkCore.Design`, `Npgsql.EntityFrameworkCore.PostgreSQL` и `dotnet-ef` | да |
| В `backend/Data/AppDbContext.cs` настроены `DbSet`, связи, `CHECK`, индексы и `snake_case` | да |
| Миграция `InitialCreate` и снимок модели лежат в `backend/Migrations/` и добавлены в Git | да |
| Строка подключения с паролем отсутствует в Git (`git grep -i password`) | да |
| `AppealService` переведён с `List<Appeal>` на `AppDbContext` (`AddScoped`) | да |
| При дубликате номера (`UniqueViolation`) возвращается `409 Conflict` | да |
| `POST`, `GET` списка, `GET` по `id`, `PATCH .../assignee`, `PATCH .../status` работают через БД | да |

---

## 7. Ответы на контрольные вопросы защиты

1. **Чем миграция отличается от `schema.sql`?**  
   *Ответ:* `schema.sql` — это ручной SQL-скрипт, который описывает состояние таблиц целиком (в учебной работе для пересоздания с нуля). Миграция EF Core — это версионированный шаг изменения схемы, генерируемый по моделям C# и хранящий историю применённых изменений в служебной таблице `__EFMigrationsHistory`, что позволяет безопасно накатывать обновления структуры без потери уже записанных строк.

2. **Где лежит пароль / строка подключения?**  
   *Ответ:* Пароль и рабочая строка подключения `ConnectionStrings:Default` не хранятся в репозитории Git. Они задаются локально через инструмент `dotnet user-secrets` (хранится в профиле пользователя ОС вне каталога проекта) либо через переменные окружения. В Git лежит только шаблон `appsettings.Development.json.example` без секретов.

3. **Какой SQL соответствует вашему `.Where(...)`?**  
   *Ответ:* Вызов `.Where(a => a.Status == normalizedStatus).OrderByDescending(a => a.CreatedAt)` преобразуется провайдером Npgsql EF Core в параметризованный запрос `SELECT ... FROM appeals WHERE status = @__normalizedStatus_0 ORDER BY created_at DESC`.
