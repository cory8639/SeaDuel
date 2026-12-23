CREATE DATABASE IF NOT EXISTS game_db
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE game_db;

-- Игроки (пароль хранится как соль и результат PBKDF2 в Base64)
CREATE TABLE IF NOT EXISTS users (
    id INT AUTO_INCREMENT PRIMARY KEY,
    username VARCHAR(50) NOT NULL UNIQUE,
    password_hash CHAR(64) NOT NULL,
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP
);

-- Игровые сессии (партии)
CREATE TABLE IF NOT EXISTS game_sessions (
    id INT AUTO_INCREMENT PRIMARY KEY,
    user_id INT NOT NULL,
    started_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    ended_at DATETIME NULL,
    score INT DEFAULT 0,
    result VARCHAR(10),      -- 'win', 'lose', 'quit'
    difficulty VARCHAR(10),  -- 'easy', 'normal', 'hard'
    FOREIGN KEY (user_id) REFERENCES users(id)
);

-- Сохранения (часть D — одно сохранение на игрока)
CREATE TABLE IF NOT EXISTS saves (
    user_id INT PRIMARY KEY,
    round_num INT NOT NULL DEFAULT 1,
    human_hp INT NOT NULL,
    bot_hp INT NOT NULL,
    difficulty VARCHAR(10) NOT NULL,
    updated_at DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (user_id) REFERENCES users(id)
);

-- Миграция существующей базы без удаления аккаунтов и статистики.
SET @ddl = IF(EXISTS(SELECT 1 FROM information_schema.columns
 WHERE table_schema=DATABASE() AND table_name='saves' AND column_name='session_id'),
 'SELECT 1', 'ALTER TABLE saves ADD COLUMN session_id INT NULL, ADD FOREIGN KEY (session_id) REFERENCES game_sessions(id)');
PREPARE stmt FROM @ddl;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;
SET @ddl = IF(EXISTS(SELECT 1 FROM information_schema.columns
 WHERE table_schema=DATABASE() AND table_name='saves' AND column_name='state_json'),
 'SELECT 1', 'ALTER TABLE saves ADD COLUMN state_json JSON NULL');
PREPARE stmt FROM @ddl;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- MySQL 8.0.18+. При первом запуске скопируйте generated password из результата.
CREATE USER IF NOT EXISTS 'sea_duel_app'@'localhost' IDENTIFIED BY RANDOM PASSWORD;
GRANT SELECT, INSERT, UPDATE, DELETE ON game_db.* TO 'sea_duel_app'@'localhost';
