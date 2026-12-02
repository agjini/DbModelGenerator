CREATE TABLE signature
(
    file_id VARCHAR(50) NOT NULL,
    user_id VARCHAR(50) NOT NULL,
    PRIMARY KEY (file_id, user_id)
);

ALTER TABLE signature ADD COLUMN file_id_new UUID;
ALTER TABLE signature DROP COLUMN file_id;
ALTER TABLE signature RENAME COLUMN file_id_new TO file_id;
