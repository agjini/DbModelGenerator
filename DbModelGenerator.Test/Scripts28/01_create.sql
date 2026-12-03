CREATE TABLE table1
(
    message TEXT
);

ALTER TABLE table1
ALTER COLUMN message TYPE json
    USING
    CASE
        WHEN message = 'Task, Done' THEN
            json_build_object('type', 't1',
                              'done', true)
        WHEN message = 'TaskAffected' THEN
            json_build_object('type', 't2, it''s (done',
                              'done', false)
END;


CREATE TABLE table2
(
    id INT
);
