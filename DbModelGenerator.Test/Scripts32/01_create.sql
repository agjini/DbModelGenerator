CREATE TABLE table1
(
    id     SERIAL NOT NULL PRIMARY KEY,
    status TEXT   NOT NULL CHECK (status IN ('draft', 'done')),
    amount INT,
    CHECK (amount > 0),
    CONSTRAINT table1_status_check2 CHECK (status <> 'it''s; (not) valid' AND coalesce(amount, 0) >= 0)
);

ALTER TABLE table1 ADD CHECK (amount < 1000);

ALTER TABLE table1 ADD CONSTRAINT table1_amount_check2 CHECK (amount BETWEEN 0 AND 999) NOT VALID;

ALTER TABLE table1
    DROP CONSTRAINT table1_amount_check2,
    ADD CONSTRAINT table1_amount_check3 CHECK (amount IN (1, 2, 3)) NO INHERIT,
    ADD COLUMN name TEXT;

ALTER TABLE table1 ADD COLUMN code VARCHAR(50);
