
/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!50503 SET NAMES utf8mb4 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `egifts` (
  `id` bigint NOT NULL AUTO_INCREMENT,
  `public_id` char(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
  `card_no` char(16) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
  `title` varchar(150) NOT NULL,
  `description` text,
  `amount` decimal(19,2) NOT NULL,
  `selling_price` decimal(19,2) NOT NULL,
  `other_discount_percent` decimal(5,2) NOT NULL DEFAULT '0.00',
  `quantity` int NOT NULL,
  `sold` int NOT NULL DEFAULT '0',
  `expiry_date` date NOT NULL,
  `self_max_buy_limit` int NOT NULL,
  `gift_max_buy_limit` int NOT NULL,
  `gift_per_recipient_limit` int NOT NULL,
  `status` varchar(10) NOT NULL DEFAULT 'ACTIVE',
  `version` int NOT NULL DEFAULT '1',
  `created_by` bigint NOT NULL,
  `created_at` datetime(6) NOT NULL,
  `updated_at` datetime(6) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_egifts_public_id` (`public_id`),
  UNIQUE KEY `uq_egifts_card_no` (`card_no`),
  KEY `fk_egifts_created_by` (`created_by`),
  KEY `ix_egifts_status_expiry` (`status`,`expiry_date`),
  CONSTRAINT `fk_egifts_created_by` FOREIGN KEY (`created_by`) REFERENCES `users` (`id`),
  CONSTRAINT `ck_egifts_discount` CHECK ((`other_discount_percent` between 0 and 100)),
  CONSTRAINT `ck_egifts_limits` CHECK (((`self_max_buy_limit` >= 0) and (`gift_max_buy_limit` >= 0) and (`gift_per_recipient_limit` >= 0))),
  CONSTRAINT `ck_egifts_price` CHECK (((`amount` > 0) and (`selling_price` > 0) and (`selling_price` <= `amount`))),
  CONSTRAINT `ck_egifts_sold` CHECK (((`quantity` >= 0) and (`sold` >= 0) and (`sold` <= `quantity`))),
  CONSTRAINT `ck_egifts_status` CHECK ((`status` in (_utf8mb4'ACTIVE',_utf8mb4'INACTIVE')))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

/*!40000 ALTER TABLE `egifts` DISABLE KEYS */;
/*!40000 ALTER TABLE `egifts` ENABLE KEYS */;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `orders` (
  `id` bigint NOT NULL AUTO_INCREMENT,
  `public_id` char(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
  `user_id` bigint NOT NULL,
  `egift_id` bigint NOT NULL,
  `payment_method_id` smallint NOT NULL,
  `buy_type` varchar(10) NOT NULL,
  `quantity` int NOT NULL,
  `face_value` decimal(19,2) NOT NULL,
  `expiry_date` date NOT NULL,
  `unit_price` decimal(19,2) NOT NULL,
  `discount_amount` decimal(19,2) NOT NULL,
  `total_amount` decimal(19,2) NOT NULL,
  `buyer_name` varchar(100) NOT NULL,
  `buyer_phone` varchar(16) NOT NULL,
  `recipient_name` varchar(100) NOT NULL,
  `recipient_phone` varchar(16) NOT NULL,
  `status` varchar(10) NOT NULL,
  `idempotency_key` varchar(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
  `created_at` datetime(6) NOT NULL,
  `paid_at` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_orders_public_id` (`public_id`),
  UNIQUE KEY `uq_orders_user_idem` (`user_id`,`idempotency_key`),
  KEY `fk_orders_egift` (`egift_id`),
  KEY `fk_orders_payment_method` (`payment_method_id`),
  KEY `ix_orders_user_created` (`user_id`,`created_at`),
  CONSTRAINT `fk_orders_egift` FOREIGN KEY (`egift_id`) REFERENCES `egifts` (`id`),
  CONSTRAINT `fk_orders_payment_method` FOREIGN KEY (`payment_method_id`) REFERENCES `payment_methods` (`id`),
  CONSTRAINT `fk_orders_user` FOREIGN KEY (`user_id`) REFERENCES `users` (`id`),
  CONSTRAINT `ck_orders_qty` CHECK ((`quantity` > 0)),
  CONSTRAINT `ck_orders_status` CHECK ((`status` in (_utf8mb4'PENDING',_utf8mb4'PAID')))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

/*!40000 ALTER TABLE `orders` DISABLE KEYS */;
/*!40000 ALTER TABLE `orders` ENABLE KEYS */;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `payment_methods` (
  `id` smallint NOT NULL AUTO_INCREMENT,
  `code` varchar(20) NOT NULL,
  `name` varchar(50) NOT NULL,
  `fixed_discount_percent` decimal(5,2) DEFAULT NULL,
  `is_active` tinyint(1) NOT NULL DEFAULT '1',
  PRIMARY KEY (`id`),
  UNIQUE KEY `code` (`code`),
  CONSTRAINT `payment_methods_chk_1` CHECK ((`fixed_discount_percent` between 0 and 100))
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

/*!40000 ALTER TABLE `payment_methods` DISABLE KEYS */;
INSERT INTO `payment_methods` VALUES (1,'KBZPAY','KBZPay',5.00,1),(2,'OTHER','Other',NULL,1);
/*!40000 ALTER TABLE `payment_methods` ENABLE KEYS */;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `refresh_tokens` (
  `id` bigint NOT NULL AUTO_INCREMENT,
  `user_id` bigint NOT NULL,
  `token_hash` binary(32) NOT NULL,
  `expires_at` datetime(6) NOT NULL,
  `revoked_at` datetime(6) DEFAULT NULL,
  `replaced_by_id` bigint DEFAULT NULL,
  `created_at` datetime(6) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_rt_hash` (`token_hash`),
  KEY `fk_rt_user` (`user_id`),
  KEY `ix_rt_replaced_by` (`replaced_by_id`),
  CONSTRAINT `fk_rt_user` FOREIGN KEY (`user_id`) REFERENCES `users` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

/*!40000 ALTER TABLE `refresh_tokens` DISABLE KEYS */;
/*!40000 ALTER TABLE `refresh_tokens` ENABLE KEYS */;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `ticket_batches` (
  `id` bigint NOT NULL AUTO_INCREMENT,
  `public_id` char(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
  `egift_id` bigint NOT NULL,
  `request_hash` binary(32) NOT NULL,
  `total` int NOT NULL,
  `idempotency_key` varchar(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
  `created_by` bigint NOT NULL,
  `created_at` datetime(6) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_batches_public_id` (`public_id`),
  UNIQUE KEY `uq_batches_idem` (`created_by`,`idempotency_key`),
  KEY `fk_tb_egift` (`egift_id`),
  CONSTRAINT `fk_tb_egift` FOREIGN KEY (`egift_id`) REFERENCES `egifts` (`id`),
  CONSTRAINT `fk_tb_user` FOREIGN KEY (`created_by`) REFERENCES `users` (`id`),
  CONSTRAINT `ck_tb_total` CHECK ((`total` between 1 and 1000))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

/*!40000 ALTER TABLE `ticket_batches` DISABLE KEYS */;
/*!40000 ALTER TABLE `ticket_batches` ENABLE KEYS */;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `tickets` (
  `id` bigint NOT NULL AUTO_INCREMENT,
  `public_id` char(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
  `egift_id` bigint NOT NULL,
  `order_id` bigint DEFAULT NULL,
  `batch_id` bigint DEFAULT NULL,
  `owner_phone` varchar(16) NOT NULL,
  `card_no` char(16) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
  `promo_lookup` binary(32) NOT NULL,
  `promo_enc` varbinary(64) NOT NULL,
  `face_value` decimal(19,2) NOT NULL,
  `expiry_date` date NOT NULL,
  `status` varchar(10) NOT NULL,
  `used_at` datetime(6) DEFAULT NULL,
  `redeemed_by` bigint DEFAULT NULL,
  `created_at` datetime(6) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_tickets_public_id` (`public_id`),
  UNIQUE KEY `uq_tickets_card_no` (`card_no`),
  UNIQUE KEY `uq_tickets_promo` (`promo_lookup`),
  KEY `fk_t_egift` (`egift_id`),
  KEY `fk_t_batch` (`batch_id`),
  KEY `fk_t_redeemed_by` (`redeemed_by`),
  KEY `ix_tickets_owner` (`owner_phone`,`status`),
  KEY `ix_tickets_order` (`order_id`),
  CONSTRAINT `fk_t_batch` FOREIGN KEY (`batch_id`) REFERENCES `ticket_batches` (`id`),
  CONSTRAINT `fk_t_egift` FOREIGN KEY (`egift_id`) REFERENCES `egifts` (`id`),
  CONSTRAINT `fk_t_order` FOREIGN KEY (`order_id`) REFERENCES `orders` (`id`),
  CONSTRAINT `fk_t_redeemed_by` FOREIGN KEY (`redeemed_by`) REFERENCES `users` (`id`),
  CONSTRAINT `ck_t_source` CHECK ((((`order_id` is null) and (`batch_id` is not null)) or ((`order_id` is not null) and (`batch_id` is null))))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

/*!40000 ALTER TABLE `tickets` DISABLE KEYS */;
/*!40000 ALTER TABLE `tickets` ENABLE KEYS */;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `users` (
  `id` bigint NOT NULL AUTO_INCREMENT,
  `public_id` char(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
  `phone` varchar(16) NOT NULL,
  `name` varchar(100) NOT NULL,
  `password_hash` varchar(255) NOT NULL,
  `role` varchar(20) NOT NULL,
  `created_at` datetime(6) NOT NULL,
  `updated_at` datetime(6) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `public_id` (`public_id`),
  UNIQUE KEY `phone` (`phone`),
  CONSTRAINT `users_chk_1` CHECK ((`role` in (_utf8mb4'ADMIN',_utf8mb4'CUSTOMER',_utf8mb4'MERCHANT')))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

/*!40000 ALTER TABLE `users` DISABLE KEYS */;
/*!40000 ALTER TABLE `users` ENABLE KEYS */;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;
