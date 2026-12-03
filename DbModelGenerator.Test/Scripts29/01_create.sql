CREATE TABLE table1
(
    id   INT NOT NULL,
    name TEXT
);

ALTER TABLE table1 UNKNOWN ACTION 'a; b';

ALTER TABLE table1 ADD COLUMN description TEXT;

ALTER TABLE unknown ADD COLUMN description TEXT;

  ALTER TABLE table1 DROP COLUMN missing;

CREATE TABLE table2
(
    id INT NOT NULL
);

CREATE TABLE IF NOT EXISTS table2
(
    other INT
);

CREATE TABLE table2
(
    other INT
);
