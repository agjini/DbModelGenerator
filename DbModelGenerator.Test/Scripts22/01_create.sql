CREATE TABLE table1
(
    id    SERIAL NOT NULL PRIMARY KEY,
    label TEXT   NOT NULL
);

-- Les commentaires sont ignorés, y compris en fin de fichier
INSERT INTO table1 (label) VALUES ('Séparateur entre observations : ---------------------------');
INSERT INTO table1 (label) VALUES ('Gabarit d''une observation -- non commenté');

ALTER TABLE table1 ADD COLUMN description TEXT; -- commentaire en fin de ligne
INSERT INTO table1 (label) VALUES ($$texte -- dans un bloc dollar$$);

ALTER TABLE table1 ADD COLUMN code VARCHAR(50);
-- dernier commentaire sans retour à la ligne