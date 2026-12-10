# Таблица сквозной приёмки по критериям ЛР1 (ЛР12)

- **Студент:** Югин Артем · Группа: **ТРИС-2-23**
- **Тема №9:** «Обращения в деканат» («Электронная приёмная деканата ИЦТЭ КГЭУ»)
- **Зафиксированная сквозная запись:** **`id = 9` · `number = ОБР-2026-0009`**

| Критерий ЛР1 | Шаг в UI и роль | Что ждали | Куда смотреть (UI / Network / SQL) |
|---|---|---|---|
| **Критерий 1 — Создать объект** | Вход под `Student` (`artem.yugin@kgeu.ru`), экран `/new`: загрузка справочника, выбор «Справка об обучении» (`1`), тема `Сквозная проверка стенда ЛР12`, описание `Проверка одного id через Vue UI, Network, PostgreSQL и рестарт API.`, нажатие «Создать». | Запрос уходит на порт `5000` (без mock), возвращается `201 Created`, сервер генерирует `id`, номер и статус `New`; строка появляется на `/`. | **UI:** на `/` отображается строка `9 · ОБР-2026-0009 · New · Справка об обучении`.<br>**Network:** `GET /api/service-types` → `200`; `POST http://localhost:5000/api/appeals` → `201 Created` (`{"id":9,"number":"ОБР-2026-0009","status":"New",...}`).<br>**SQL:** `SELECT id, number, status, service_type_id FROM appeals WHERE id = 9;` → строка `id = 9`, `ОБР-2026-0009`, `New`. |
| **Критерий 2 — Назначить исполнителя** | Выход → вход под `ViceDean` (`galeev.mr@kgeu.ru`), экран `/`: в строке `id = 9` выбор сотрудника `Соколова Елена Сергеевна` (`id = 2`) из списка, нажатие «Назначить». | Назначается `assigneeUserId = 2`, статус обращения не меняется и остаётся `New`. | **UI:** в столбце «Исполнитель» отображается `Соколова Елена Сергеевна (id=2)`, статус `New`.<br>**Network:** `GET /api/users/staff` → `200`; `PATCH http://localhost:5000/api/appeals/9/assignee` (`{"assigneeUserId":2}`) → `200 OK`.<br>**SQL:** `SELECT id, status, assignee_user_id FROM appeals WHERE id = 9;` → `status = 'New'`, `assignee_user_id = 2`. |
| **Критерий 3 — В работу (`InProgress`)** | Выход → вход под `Staff` (`sokolova.es@kgeu.ru`), экран `/`: в строке `id = 9` нажатие «В работу». | Назначенный сотрудник переводит закреплённую за ним запись в статус `InProgress` (чужой `Staff` получил бы `403`). | **UI:** статус строки `9 · ОБР-2026-0009` сменился на `InProgress` (кнопки «Закрыть» / «Отменить»).<br>**Network:** `PATCH http://localhost:5000/api/appeals/9/status` (`{"status":"InProgress"}`) → `200 OK`.<br>**SQL:** `SELECT id, number, title, status, assignee_user_id FROM appeals WHERE id = 9;` → `9 | ОБР-2026-0009 | InProgress | 2`. |

---

## Проверка сохранности после рестарта API

1. Сервер `dotnet run` остановлен и запущен повторно на `http://localhost:5000`.
2. Выполнен вход (`POST /api/auth/login` под `sokolova.es@kgeu.ru`) и запрос `GET http://localhost:5000/api/appeals/9`.
3. **Результат:** сервер вернул `HTTP 200 OK` с записью `id = 9`, `number = "ОБР-2026-0009"`, `status = "InProgress"`, `assigneeUserId = 2`.
