-- 1. Фильтр: обращения в статусе New
SELECT number, title, status
FROM appeals
WHERE status = 'New';

-- 2. Сортировка: обращения от новых к старым
SELECT number, title, status, created_at
FROM appeals
ORDER BY created_at DESC;

-- 3. Соединение (JOIN): список обращений с названием услуги из справочника и пользователями
SELECT
    a.number,
    a.title,
    s.name AS service_type_name,
    u_author.full_name AS author_name,
    u_assignee.full_name AS assignee_name,
    a.status,
    a.created_at
FROM appeals AS a
JOIN service_types AS s ON s.id = a.service_type_id
JOIN users AS u_author ON u_author.id = a.created_by_user_id
LEFT JOIN users AS u_assignee ON u_assignee.id = a.assignee_user_id
ORDER BY a.created_at DESC;

-- 4. Подсчёт (GROUP BY): сводка количества обращений по статусам
SELECT status, COUNT(*) AS count
FROM appeals
GROUP BY status
ORDER BY status;

-- 5. Подсчёт нагрузки по услугам (JOIN + GROUP BY): распределение обращений по категориям
SELECT
    s.name AS service_type,
    COUNT(*) AS cnt
FROM appeals AS a
JOIN service_types AS s ON s.id = a.service_type_id
GROUP BY s.name
ORDER BY cnt DESC;

-- 6. Проверка ограничения CHECK (выполнять вручную отдельно; должна завершиться отказом БД):
-- INSERT INTO appeals (number, title, description, service_type_id, status, created_by_user_id)
-- VALUES ('ОБР-2026-9999', 'Тест неверного статуса', 'Проверка ограничения CHECK на статус Done.', 1, 'Done', 1);
