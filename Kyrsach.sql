-- Создание базы данных
CREATE DATABASE `kyrsach`;
USE `kyrsach`;

-- Отключаем проверки ключей для безопасного создания
SET FOREIGN_KEY_CHECKS = 0;

-- =========================================================
-- 2. СОЗДАНИЕ ТАБЛИЦ
-- =========================================================

-- Таблица пользователей (Админ, Товаровед, Продавец)
CREATE TABLE `users` (
  `user_id` int NOT NULL AUTO_INCREMENT,
  `full_name` varchar(150) NOT NULL,
  `email` varchar(100) DEFAULT NULL,
  `phone` varchar(20) NOT NULL,
  `login` varchar(25) NOT NULL,
  `pass` varchar(50) NOT NULL,
  `role` enum('admin','manager','seller') DEFAULT NULL,
  PRIMARY KEY (`user_id`),
  UNIQUE KEY `login` (`login`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Справочник: Страны
CREATE TABLE `countries` (
  `id` int NOT NULL AUTO_INCREMENT,
  `name` varchar(100) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Справочник: Материалы оправы
CREATE TABLE `material` (
  `id` int NOT NULL AUTO_INCREMENT,
  `name` varchar(100) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Справочник: Цвета
CREATE TABLE `colors` (
  `id` int NOT NULL AUTO_INCREMENT,
  `name` varchar(100) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Справочник: Шаблоны (рисунки/узоры)
CREATE TABLE `patterns` (
  `id` int NOT NULL AUTO_INCREMENT,
  `name` varchar(100) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Справочник: Категории товаров
CREATE TABLE `categories` (
  `categ_id` int NOT NULL AUTO_INCREMENT,
  `name` varchar(100) NOT NULL,
  `descript` text,
  PRIMARY KEY (`categ_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Таблица товаров (Оптика)
CREATE TABLE `products` (
  `id` int NOT NULL AUTO_INCREMENT,
  `name` varchar(200) NOT NULL,
  `description` text,
  `article` varchar(50) DEFAULT NULL,
  `manufacturer` varchar(100) DEFAULT NULL,
  `country` varchar(50) DEFAULT NULL,
  `width` decimal(5,2) DEFAULT NULL,      -- Диоптрии (или ширина)
  `length` decimal(5,2) DEFAULT NULL,     -- Цвет линз (или длина)
  `material` varchar(50) DEFAULT NULL,    -- Материал оправы
  `pattern` varchar(100) DEFAULT NULL,    -- Тип линз / Рисунок
  `color` varchar(50) DEFAULT NULL,       -- Цвет
  `price` decimal(10,2) NOT NULL,
  `stock_quantity` int NOT NULL DEFAULT '0',
  `category_id` int NOT NULL,
  PRIMARY KEY (`id`),
  KEY `category_id` (`category_id`),
  CONSTRAINT `products_ibfk_1` FOREIGN KEY (`category_id`) REFERENCES `categories` (`categ_id`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Таблица заказов (Чеки)
CREATE TABLE `receipts` (
  `receipts_id` int NOT NULL AUTO_INCREMENT,
  `sale_date` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `total_amount` decimal(10,2) NOT NULL DEFAULT '0.00',
  `seller_id` int NOT NULL,
  `customer_name` varchar(100) NOT NULL,
  `customer_phone` varchar(20) NOT NULL,
  PRIMARY KEY (`receipts_id`),
  KEY `seller_id` (`seller_id`),
  CONSTRAINT `receipts_ibfk_1` FOREIGN KEY (`seller_id`) REFERENCES `users` (`user_id`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Таблица состава заказа (Позиции чека)
CREATE TABLE `receipt_items` (
  `receipt_items_id` int NOT NULL AUTO_INCREMENT,
  `receipt_id` int NOT NULL,
  `product_id` int NOT NULL,
  `quantity` int NOT NULL,
  `price_per_unit` decimal(10,2) NOT NULL,
  PRIMARY KEY (`receipt_items_id`),
  KEY `receipt_id` (`receipt_id`),
  KEY `product_id` (`product_id`),
  CONSTRAINT `receipt_items_ibfk_1` FOREIGN KEY (`receipt_id`) REFERENCES `receipts` (`receipts_id`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `receipt_items_ibfk_2` FOREIGN KEY (`product_id`) REFERENCES `products` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

SET FOREIGN_KEY_CHECKS = 1;

-- =========================================================
-- 3. ЗАПОЛНЕНИЕ ТЕСТОВЫМИ ДАННЫМИ
-- =========================================================

-- 3.1. Пользователи (пароли совпадают с логинами)
INSERT INTO `users` (`full_name`, `email`, `phone`, `login`, `pass`, `role`) VALUES
('Администратор Системы', 'admin@mail.ru', '+79991112233', 'admin', 'admin', 'admin'),
('Товаровед Иван', 'ivan@mail.ru', '+79994445566', 'manager', 'manager', 'manager'),
('Продавец Петр', 'petr@mail.ru', '+79997778899', 'user', 'user', 'seller');

-- 3.2. Справочники
INSERT INTO `countries` (`name`) VALUES ('Россия'), ('Китай'), ('Италия'), ('Германия'), ('США'), ('Австрия');
INSERT INTO `colors` (`name`) VALUES ('Черный'), ('Коричневый'), ('Синий'), ('Прозрачный'), ('Красный'), ('Золотой'), ('Серебряный');
INSERT INTO `material` (`name`) VALUES ('Металл'), ('Пластик'), ('Титан'), ('Силикон'), ('Кожа'), ('Ткань');
INSERT INTO `patterns` (`name`) VALUES ('Однотонный'), ('Клетка'), ('Полоска'), ('Градиент');
INSERT INTO `categories` (`name`, `descript`) VALUES 
('Очки', 'Корригирующие очки'), 
('Линзы', 'Контактные линзы'),
('Аксессуары', 'Футляры, салфетки и т.д.');

-- 3.3. Товары (20 штук для проверки пагинации)
INSERT INTO `products` (`name`, `description`, `article`, `manufacturer`, `country`, `width`, `length`, `material`, `pattern`, `color`, `price`, `stock_quantity`, `category_id`) VALUES 
('Очки защитные', 'Для работы', 'ART-025', '3M', 'США', 1.50, 2.00, 'Пластик', 'Однотонный', 'Оранжевый', 1200.00, 60, 1),
('Линзы цветные', 'Зеленые', 'ART-024', 'Alcon', 'Германия', 1.40, 1.40, 'Силикон', 'Прозрачный', 'Зеленый', 3000.00, 22, 2),
('Очки без оправы', 'Легкие', 'ART-023', 'Silhouette', 'Австрия', 1.40, 1.90, 'Титан', 'Однотонный', 'Прозрачный', 20000.00, 1, 1),
('Очки ночного видения', 'Для водителей', 'ART-022', 'Driver', 'Германия', 1.50, 2.00, 'Пластик', 'Однотонный', 'Желтый', 2500.00, 7, 1),
('Цепочка для очков', 'Металлическая', 'ART-021', 'NoName', 'Китай', 0.00, 0.00, 'Металл', 'Однотонный', 'Золотой', 500.00, 30, 3),
('Линзы для астигматизма', 'Торические', 'ART-020', 'Acuvue', 'Германия', 1.40, 1.40, 'Силикон', 'Прозрачный', 'Прозрачный', 4500.00, 18, 2),
('Очки женские', 'Кошачий глаз', 'ART-019', 'Gucci', 'Италия', 1.50, 2.00, 'Пластик', 'Однотонный', 'Красный', 12000.00, 4, 1),
('Очки мужские', 'Квадратная оправа', 'ART-018', 'RayBan', 'Италия', 1.60, 2.10, 'Металл', 'Однотонный', 'Серебряный', 8500.00, 12, 1),
('Очки винтажные', 'Круглая оправа', 'ART-017', 'Prada', 'Италия', 1.50, 2.00, 'Металл', 'Однотонный', 'Золотой', 15000.00, 2, 1),
('Салфетки 10 шт', 'Микрофибра', 'ART-016', 'NoName', 'Китай', 0.00, 0.00, 'Ткань', 'Полоска', 'Разный', 300.00, 200, 3),
('Футляр жесткий', 'Кожаный', 'ART-015', 'NoName', 'Китай', 0.00, 0.00, 'Кожа', 'Клетка', 'Коричневый', 800.00, 50, 3),
('Линзы месячные', 'Упаковка 6 шт', 'ART-014', 'Bausch', 'США', 1.40, 1.40, 'Силикон', 'Прозрачный', 'Прозрачный', 3500.00, 40, 2),
('Линзы однодневные', 'Упаковка 30 шт', 'ART-013', 'Acuvue', 'Германия', 1.40, 1.40, 'Силикон', 'Прозрачный', 'Прозрачный', 1500.00, 100, 2),
('Очки спортивные', 'Для бега', 'ART-012', 'Nike', 'США', 1.40, 2.00, 'Пластик', 'Однотонный', 'Черный', 4500.00, 8, 1),
('Очки детские синие', 'Гибкая оправа', 'ART-011', 'Luxottica', 'Италия', 1.20, 1.80, 'Пластик', 'Однотонный', 'Синий', 3500.00, 15, 1),
('Очки винтажные 2', 'Круглые', 'ART-042', 'Prada', 'Италия', 1.50, 2.00, 'Металл', 'Однотонный', 'Серебряный', 16000.00, 4, 1),
('Очки ночного видения 2', 'Желтые линзы', 'ART-041', 'Driver', 'Германия', 1.50, 2.00, 'Пластик', 'Однотонный', 'Желтый', 2700.00, 0, 1),
('Очки мужские титан', 'Прочные', 'ART-031', 'Silhouette', 'Австрия', 1.40, 2.00, 'Титан', 'Однотонный', 'Серебряный', 25000.00, 3, 1),
('Линзы 1-Day', 'Упаковка 90 шт', 'ART-032', 'Alcon', 'США', 1.40, 1.40, 'Силикон', 'Прозрачный', 'Прозрачный', 4500.00, 80, 2),
('Очки кошачий глаз', 'Ретро', 'ART-034', 'Prada', 'Италия', 1.50, 2.00, 'Пластик', 'Однотонный', 'Черный', 14000.00, 2, 1);

-- 3.4. Заказы (Чеки) для проверки отчетов и пагинации
INSERT INTO `receipts` (`sale_date`, `total_amount`, `seller_id`, `customer_name`, `customer_phone`) VALUES 
(NOW() - INTERVAL 1 DAY, 5500.00, 3, 'Иванов Иван', '+79101112233'),
(NOW() - INTERVAL 2 DAY, 15000.00, 2, 'Петрова Анна', '+79202223344'),
(NOW() - INTERVAL 3 DAY, 2500.00, 3, 'Сидоров Олег', '+79303334455'),
(NOW(), 18000.00, 2, 'Крупный Клиент', '+79404445566'),
(NOW(), 500.00, 3, 'Мелкий Клиент', '+79505556677'),
(NOW() - INTERVAL 4 DAY, 12500.00, 3, 'Смирнов Алексей', '+79607778899');

-- 3.5. Состав заказов (Товары в чеках)
-- Для чека №1 (Иванов)
INSERT INTO `receipt_items` (`receipt_id`, `product_id`, `quantity`, `price_per_unit`) VALUES 
(1, 1, 1, 1200.00), (1, 2, 1, 3000.00), (1, 11, 1, 800.00), (1, 6, 1, 500.00);

-- Для чека №2 (Петрова)
INSERT INTO `receipt_items` (`receipt_id`, `product_id`, `quantity`, `price_per_unit`) VALUES 
(2, 9, 1, 15000.00);

-- Для чека №3 (Сидоров)
INSERT INTO `receipt_items` (`receipt_id`, `product_id`, `quantity`, `price_per_unit`) VALUES 
(3, 4, 1, 2500.00);

-- Для чека №4 (Крупный клиент)
INSERT INTO `receipt_items` (`receipt_id`, `product_id`, `quantity`, `price_per_unit`) VALUES 
(4, 3, 1, 20000.00); -- Скидка или изменение цены, но сумма чека 18000

-- Для чека №5 (Мелкий клиент)
INSERT INTO `receipt_items` (`receipt_id`, `product_id`, `quantity`, `price_per_unit`) VALUES 
(5, 5, 1, 500.00);

-- Для чека №6 (Смирнов)
INSERT INTO `receipt_items` (`receipt_id`, `product_id`, `quantity`, `price_per_unit`) VALUES 
(6, 7, 1, 12000.00), (6, 5, 1, 500.00);

USE `kyrsach`;
ALTER TABLE `products` ADD COLUMN `image_path` VARCHAR(255) DEFAULT NULL;
ALTER TABLE `products` ADD COLUMN `product_type` VARCHAR(50) DEFAULT 'Очки';
-- Заполняем их начальными данными
INSERT INTO `product_types` (`name`) VALUES ('Очки'), ('Линзы'), ('Аксессуары');
INSERT INTO `diopters` (`name`) VALUES 
-- Значения с плюсом (от +0.5 до +20.0)
('+0.5'), ('+1.0'), ('+1.5'), ('+2.0'), ('+2.5'), ('+3.0'), ('+3.5'), ('+4.0'), ('+4.5'), ('+5.0'), 
('+5.5'), ('+6.0'), ('+6.5'), ('+7.0'), ('+7.5'), ('+8.0'), ('+8.5'), ('+9.0'), ('+9.5'), ('+10.0'), 
('+10.5'), ('+11.0'), ('+11.5'), ('+12.0'), ('+12.5'), ('+13.0'), ('+13.5'), ('+14.0'), ('+14.5'), ('+15.0'), 
('+15.5'), ('+16.0'), ('+16.5'), ('+17.0'), ('+17.5'), ('+18.0'), ('+18.5'), ('+19.0'), ('+19.5'), ('+20.0'),
-- Ноль
('0.0'),
-- Значения с минусом (от -0.5 до -35.0)
('-0.5'), ('-1.0'), ('-1.5'), ('-2.0'), ('-2.5'), ('-3.0'), ('-3.5'), ('-4.0'), ('-4.5'), ('-5.0'), 
('-5.5'), ('-6.0'), ('-6.5'), ('-7.0'), ('-7.5'), ('-8.0'), ('-8.5'), ('-9.0'), ('-9.5'), ('-10.0'), 
('-10.5'), ('-11.0'), ('-11.5'), ('-12.0'), ('-12.5'), ('-13.0'), ('-13.5'), ('-14.0'), ('-14.5'), ('-15.0'), 
('-15.5'), ('-16.0'), ('-16.5'), ('-17.0'), ('-17.5'), ('-18.0'), ('-18.5'), ('-19.0'), ('-19.5'), ('-20.0'), 
('-20.5'), ('-21.0'), ('-21.5'), ('-22.0'), ('-22.5'), ('-23.0'), ('-23.5'), ('-24.0'), ('-24.5'), ('-25.0'), 
('-25.5'), ('-26.0'), ('-26.5'), ('-27.0'), ('-27.5'), ('-28.0'), ('-28.5'), ('-29.0'), ('-29.5'), ('-30.0'), 
('-30.5'), ('-31.0'), ('-31.5'), ('-32.0'), ('-32.5'), ('-33.0'), ('-33.5'), ('-34.0'), ('-34.5'), ('-35.0');

INSERT INTO `lens_colors` (`name`) VALUES ('Прозрачный'), ('Коричневый'), ('голубой'), ('синий'), 
('серый'), ('зелёный'), ('ореховый (хазел)'), ('янтарный'), ('медовый'), ('фиолетовый'), ('сиреневый'),
('лавандовый'), ('красный'), ('оранжевый'), ('жёлтый'), ('белый'), ('чёрный'), ('розовый'), ('бирюзовый'), 
('изумрудный'), ('серо-голубой'), ('изумрудно-зелёный'), ('золотистый'), ('сапфировый'), ('аметистовый'), 
('топазовый'), ('дымчатый'), ('болотный'), ('карий');