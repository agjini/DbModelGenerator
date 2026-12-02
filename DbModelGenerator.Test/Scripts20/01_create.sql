CREATE TABLE table1
(
    id   SERIAL    NOT NULL,
    test TIMESTAMP NOT NULL,
    PRIMARY KEY (id)
);

DO $$
    BEGIN
        IF EXISTS (SELECT 1
                   FROM information_schema.columns
                   WHERE table_schema = current_schema()
                     AND table_name = 'datagroup'
                     AND column_name = 'id') THEN
            ALTER TABLE table1
                ALTER COLUMN id DROP DEFAULT,
                ALTER COLUMN id TYPE VARCHAR(50) USING id::VARCHAR;
            ALTER TABLE table1 RENAME COLUMN id TO code;
        END IF;
    END $$;

DROP SEQUENCE IF EXISTS table1_id_seq;