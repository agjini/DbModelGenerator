CREATE TABLE table1
(
    push_method TEXT,
    tags        VARCHAR(50)[]
);

DO
$$
    BEGIN
        IF EXISTS (SELECT 1 FROM information_schema.columns WHERE column_name = 'push_method') THEN
            ALTER TABLE table1
                ALTER COLUMN push_method TYPE varchar(10)[]
                USING string_to_array(push_method, ',');
        END IF;
    END
$$;
