-- 1. Фильтр: обращения в статусе New
SELECT a.number, a.title, st.code AS status
FROM appeals AS a
JOIN appeal_statuses AS st ON st.id = a.status_id
WHERE st.code = 'New';

-- 2. Сортировка: обращения от новых к старым
SELECT a.number, a.title, st.code AS status, a.created_at
FROM appeals AS a
JOIN appeal_statuses AS st ON st.id = a.status_id
ORDER BY a.created_at DESC;

-- 3. Соединение (JOIN): список обращений с названием услуги, статусом и пользователями
SELECT
    a.number,
    a.title,
    s.name AS service_type_name,
    u_author.full_name AS author_name,
    u_assignee.full_name AS assignee_name,
    st.code AS status,
    a.created_at
FROM appeals AS a
JOIN service_types AS s ON s.id = a.service_type_id
JOIN appeal_statuses AS st ON st.id = a.status_id
JOIN users AS u_author ON u_author.id = a.created_by_user_id
LEFT JOIN users AS u_assignee ON u_assignee.id = a.assignee_user_id
ORDER BY a.created_at DESC;

-- 4. Подсчёт (GROUP BY): сводка количества обращений по статусам
SELECT st.code AS status, COUNT(*) AS count
FROM appeals AS a
JOIN appeal_statuses AS st ON st.id = a.status_id
GROUP BY st.code
ORDER BY st.code;

-- 5. Подсчёт нагрузки по услугам (JOIN + GROUP BY): распределение обращений по категориям
SELECT
    s.name AS service_type,
    COUNT(*) AS cnt
FROM appeals AS a
JOIN service_types AS s ON s.id = a.service_type_id
GROUP BY s.name
ORDER BY cnt DESC;

-- 6. Проверка ограничения FK (выполнять вручную отдельно; должна завершиться отказом БД):
-- INSERT INTO appeals (number, title, description, service_type_id, status_id, created_by_user_id)
-- VALUES ('ОБР-2026-9999', 'Тест неверного статуса', 'Проверка внешнего ключа status_id на значение 99.', 1, 99, 1);
