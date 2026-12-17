BEGIN;
CREATE TABLE labels (
    request uuid PRIMARY KEY,
    shipment uuid NOT NULL,
    grams integer NOT NULL CHECK (grams BETWEEN 1 AND 30000),
    number integer GENERATED ALWAYS AS IDENTITY UNIQUE
);
COMMIT;
