DROP TABLE IF EXISTS users CASCADE;

CREATE TABLE users (
    id                   SERIAL PRIMARY KEY,
    user_name            VARCHAR(256) NOT NULL CHECK (btrim(user_name) <> ''),
    normalized_user_name VARCHAR(256) NOT NULL CHECK (btrim(normalized_user_name) <> ''),
    email                VARCHAR(256) NOT NULL CHECK (btrim(email) <> ''),
    normalized_email     VARCHAR(256) NOT NULL CHECK (btrim(normalized_email) <> ''),
    email_confirmed      BOOLEAN      NOT NULL DEFAULT FALSE,
    password_hash        TEXT         NOT NULL CHECK (btrim(password_hash) <> ''),
    security_stamp       VARCHAR(64)  NOT NULL CHECK (btrim(security_stamp) <> ''),
    concurrency_stamp    VARCHAR(64)  NOT NULL CHECK (btrim(concurrency_stamp) <> ''),
    is_active            BOOLEAN      NOT NULL DEFAULT TRUE
);

CREATE UNIQUE INDEX ux_users_normalized_user_name
    ON users (normalized_user_name);

CREATE UNIQUE INDEX ux_users_normalized_email
    ON users (normalized_email);
