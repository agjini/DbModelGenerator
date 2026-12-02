CREATE TABLE public.table1
(
    id   SERIAL NOT NULL PRIMARY KEY,
    name TEXT   NOT NULL
);

CREATE TABLE "public"."table2"
(
    id SERIAL NOT NULL PRIMARY KEY
);

ALTER TABLE public.table1 ADD COLUMN file_id UUID;
UPDATE public.table1 SET name = id::text;
ALTER TABLE IF EXISTS "public"."table1" RENAME COLUMN file_id TO document_id;

ALTER TABLE public.table1
    ADD CONSTRAINT fk_table2
        FOREIGN KEY (document_id)
            REFERENCES public.table2 (id);

DROP TABLE public.table2;
