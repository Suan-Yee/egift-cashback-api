CREATE TABLE merchants (
  id         BIGINT AUTO_INCREMENT PRIMARY KEY,
  public_id  CHAR(36) CHARACTER SET ascii COLLATE ascii_bin     NOT NULL UNIQUE,
  name       VARCHAR(100) NOT NULL,
  is_active  BOOLEAN      NOT NULL DEFAULT 1,
  created_at DATETIME(6)  NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE users (
  id BIGINT AUTO_INCREMENT PRIMARY KEY,
  public_id CHAR(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL UNIQUE,
  phone VARCHAR(15) NOT NULL UNIQUE,
  phone_verified_at DATETIME(6) NULL,
  name VARCHAR(100) NOT NULL,
  password_hash VARCHAR(255) NOT NULL,
  role VARCHAR(20) NOT NULL CHECK (role IN ('ADMIN','CUSTOMER','MERCHANT')),
  merchant_id BIGINT NULL,
  CONSTRAINT fk_users_merchant FOREIGN KEY (merchant_id) REFERENCES merchants(id),
  created_at DATETIME(6) NOT NULL,
  updated_at DATETIME(6) NOT NULL,
  CHECK (role <> 'MERCHANT' OR merchant_id IS NOT NULL)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE payment_methods (
  id SMALLINT AUTO_INCREMENT PRIMARY KEY,
  code VARCHAR(20) NOT NULL UNIQUE,
  name VARCHAR(50) NOT NULL,
  fixed_discount_percent DECIMAL(5,2) NULL CHECK (fixed_discount_percent BETWEEN 0 AND 100),
  is_active BOOLEAN NOT NULL DEFAULT 1
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE egifts (
  id                       BIGINT AUTO_INCREMENT PRIMARY KEY,
  public_id                CHAR(36) CHARACTER SET ascii COLLATE ascii_bin        NOT NULL,
  title                    VARCHAR(150)    NOT NULL,
  description              TEXT   NULL,
  amount                   DECIMAL(19,2)   NOT NULL,                    -- face value when redeemed
  selling_price            DECIMAL(19,2)   NOT NULL,                    -- price before payment discount
  other_discount_percent   DECIMAL(5,2)    NOT NULL DEFAULT 0,
  quantity                 INT    NOT NULL,
  sold                     INT    NOT NULL DEFAULT 0,          -- reserved pending purchases + paid purchases + reserved/issued CMS tickets
  expiry_date              DATE            NOT NULL,
  self_max_buy_limit       INT    NOT NULL,
  gift_max_buy_limit       INT    NOT NULL,
  gift_per_recipient_limit INT    NOT NULL,
  status                   VARCHAR(10)     NOT NULL DEFAULT 'ACTIVE',   -- ACTIVE | INACTIVE
  version                  INT    NOT NULL DEFAULT 1,          -- optimistic concurrency (admin edits)
  created_by               BIGINT NOT NULL,
  created_at               DATETIME(6)     NOT NULL,
  updated_at               DATETIME(6)     NOT NULL,
  CONSTRAINT uq_egifts_public_id UNIQUE (public_id),
  CONSTRAINT fk_egifts_created_by FOREIGN KEY (created_by) REFERENCES users(id),
  CONSTRAINT ck_egifts_sold     CHECK (quantity >= 0 AND sold >= 0 AND sold <= quantity),
  CONSTRAINT ck_egifts_price    CHECK (amount > 0 AND selling_price > 0 AND selling_price <= amount),
  CONSTRAINT ck_egifts_discount CHECK (other_discount_percent BETWEEN 0 AND 100),
  CONSTRAINT ck_egifts_limits CHECK (self_max_buy_limit >= 0 AND gift_max_buy_limit >= 0 AND gift_per_recipient_limit >= 0),
  CONSTRAINT ck_egifts_status CHECK (status IN ('ACTIVE','INACTIVE'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE orders (
  id                BIGINT AUTO_INCREMENT PRIMARY KEY,
  public_id         CHAR(36) CHARACTER SET ascii COLLATE ascii_bin        NOT NULL,
  user_id           BIGINT NOT NULL,
  egift_id          BIGINT NOT NULL,
  buy_type          VARCHAR(10)     NOT NULL,                 -- SELF | GIFT
  quantity          INT    NOT NULL,
  face_value        DECIMAL(19,2)   NOT NULL,                 -- snapshots: later eGift edits change nothing here
  expiry_date       DATE            NOT NULL,                 -- snapshot at checkout
  unit_price        DECIMAL(19,2)   NOT NULL,
  other_discount_percent DECIMAL(5,2) NOT NULL,
  discount_amount   DECIMAL(19,2)   NULL,                     -- set when paid (depends on the payment method)
  total_amount      DECIMAL(19,2)   NULL,
  buyer_name        VARCHAR(100)    NOT NULL,
  buyer_phone       VARCHAR(15)     NOT NULL,                 -- E.164, e.g. +959xxxxxxxxx
  recipient_name    VARCHAR(100)    NOT NULL,                 -- = buyer for SELF
  recipient_phone   VARCHAR(15)     NOT NULL,
  status            VARCHAR(10)     NOT NULL,                 -- PENDING | PAID | EXPIRED | REFUNDED
  idempotency_key   VARCHAR(64) CHARACTER SET ascii COLLATE ascii_bin     NOT NULL,
  request_hash      BINARY(32)      NOT NULL,
  reserved_until    DATETIME(6)     NOT NULL,
  created_at        DATETIME(6)     NOT NULL,
  paid_at           DATETIME(6)     NULL,
  CONSTRAINT uq_orders_public_id UNIQUE (public_id),
  CONSTRAINT uq_orders_user_idem UNIQUE (user_id, idempotency_key), -- idempotent checkout
  CONSTRAINT fk_orders_user   FOREIGN KEY (user_id)           REFERENCES users(id),
  CONSTRAINT fk_orders_egift  FOREIGN KEY (egift_id)          REFERENCES egifts(id),
  CONSTRAINT ck_orders_qty    CHECK (quantity > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE purchase_counters (
  egift_id   BIGINT NOT NULL,
  phone      VARCHAR(15)     NOT NULL,
  role       VARCHAR(12)     NOT NULL,                        -- SELF_BUYER | GIFT_BUYER | RECIPIENT
  count      INT    NOT NULL DEFAULT 0,
  updated_at DATETIME(6)     NOT NULL,
  PRIMARY KEY (egift_id, phone, role),
  CONSTRAINT ck_pc_count CHECK (count >= 0),
  CONSTRAINT fk_pc_egift FOREIGN KEY (egift_id) REFERENCES egifts(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE payments (                                       -- one row per payment attempt
  id                BIGINT AUTO_INCREMENT PRIMARY KEY,
  public_id         CHAR(36) CHARACTER SET ascii COLLATE ascii_bin        NOT NULL,                 -- sent to the provider as our reference
  order_id          BIGINT NOT NULL,
  payment_method_id SMALLINT NOT NULL,
  discount_amount   DECIMAL(19,2)   NOT NULL,
  amount            DECIMAL(19,2)   NOT NULL,                 -- what the customer must pay
  status            VARCHAR(12)     NOT NULL,                 -- INITIATED | CAPTURED | FAILED | NEEDS_REFUND | REFUNDED
  provider_txn_id   VARCHAR(64) CHARACTER SET ascii COLLATE ascii_bin     NULL,
  created_at        DATETIME(6)     NOT NULL,
  completed_at      DATETIME(6)     NULL,
  CONSTRAINT uq_payments_public_id UNIQUE (public_id),
  CONSTRAINT uq_payments_order_method UNIQUE (order_id, payment_method_id), -- retry returns the same attempt
  CONSTRAINT fk_pay_order  FOREIGN KEY (order_id)          REFERENCES orders(id),
  CONSTRAINT fk_pay_method FOREIGN KEY (payment_method_id) REFERENCES payment_methods(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE ticket_batches (
  id              BIGINT AUTO_INCREMENT PRIMARY KEY,
  public_id       CHAR(36) CHARACTER SET ascii COLLATE ascii_bin        NOT NULL,
  egift_id        BIGINT NOT NULL,
  recipients_json JSON            NOT NULL,
  face_value      DECIMAL(19,2) NOT NULL,                      -- snapshot at reservation
  expiry_date     DATE NOT NULL,
  request_hash    BINARY(32) NOT NULL,
  total           INT    NOT NULL,
  status          VARCHAR(10)     NOT NULL,                   -- QUEUED | COMPLETED | FAILED
  attempts        INT    NOT NULL DEFAULT 0,
  idempotency_key VARCHAR(64) CHARACTER SET ascii COLLATE ascii_bin     NOT NULL,
  created_by      BIGINT NOT NULL,
  created_at      DATETIME(6)     NOT NULL,
  completed_at    DATETIME(6)     NULL,
  CONSTRAINT uq_batches_public_id UNIQUE (public_id),
  CONSTRAINT uq_batches_idem UNIQUE (created_by, idempotency_key),
  CONSTRAINT fk_tb_egift FOREIGN KEY (egift_id)   REFERENCES egifts(id),
  CONSTRAINT fk_tb_user  FOREIGN KEY (created_by) REFERENCES users(id),
  CONSTRAINT ck_tb_total CHECK (total BETWEEN 1 AND 1000),
  CONSTRAINT ck_tb_recipients CHECK (JSON_VALID(recipients_json) = 1)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE tickets (
  id           BIGINT AUTO_INCREMENT PRIMARY KEY,
  public_id    CHAR(36) CHARACTER SET ascii COLLATE ascii_bin        NOT NULL,
  egift_id     BIGINT NOT NULL,
  order_id     BIGINT NULL,                          -- bought in the store
  batch_id     BIGINT NULL,                          -- or issued from the CMS
  owner_phone  VARCHAR(15)     NOT NULL,                      -- E.164
  card_no      CHAR(16) CHARACTER SET ascii COLLATE ascii_bin        NOT NULL,                      -- visible number, shown as GC-XXXX-XXXX-XXXX-XXXX
  promo_lookup BINARY(32)      NOT NULL,                      -- HMAC-SHA256(promo code)
  promo_enc    VARBINARY(64)   NOT NULL,                      -- keyVersion | nonce | ciphertext | tag (AES-256-GCM)
  face_value   DECIMAL(19,2)   NOT NULL,
  expiry_date  DATE            NOT NULL,
  status       VARCHAR(10)     NOT NULL,                      -- ACTIVE | USED | REVOKED (expired = ACTIVE + past date)
  used_at      DATETIME(6)     NULL,
  created_at   DATETIME(6)     NOT NULL,
  CONSTRAINT uq_tickets_public_id UNIQUE (public_id),
  CONSTRAINT uq_tickets_card_no UNIQUE (card_no),
  CONSTRAINT uq_tickets_promo UNIQUE (promo_lookup),
  CONSTRAINT fk_t_egift FOREIGN KEY (egift_id) REFERENCES egifts(id),
  CONSTRAINT fk_t_order FOREIGN KEY (order_id) REFERENCES orders(id),
  CONSTRAINT fk_t_batch FOREIGN KEY (batch_id) REFERENCES ticket_batches(id),
  CONSTRAINT ck_t_source CHECK ((order_id IS NULL AND batch_id IS NOT NULL) OR (order_id IS NOT NULL AND batch_id IS NULL))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE redemptions (
  id           BIGINT AUTO_INCREMENT PRIMARY KEY,
  ticket_id    BIGINT NOT NULL,
  merchant_id  BIGINT NOT NULL,
  redeemed_by  BIGINT NOT NULL,                      -- staff user
  merchant_ref VARCHAR(64)     NOT NULL,                      -- the shop's bill number
  created_at   DATETIME(6)     NOT NULL,
  CONSTRAINT uq_redemptions_ticket UNIQUE (ticket_id), -- a ticket can be redeemed once
  CONSTRAINT fk_r_ticket   FOREIGN KEY (ticket_id)   REFERENCES tickets(id),
  CONSTRAINT fk_r_merchant FOREIGN KEY (merchant_id) REFERENCES merchants(id),
  CONSTRAINT fk_r_user     FOREIGN KEY (redeemed_by) REFERENCES users(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE refresh_tokens (
  id             BIGINT AUTO_INCREMENT PRIMARY KEY,
  user_id        BIGINT NOT NULL,
  family_id      CHAR(36) CHARACTER SET ascii COLLATE ascii_bin        NOT NULL,
  family_started_at DATETIME(6)  NOT NULL,                    -- caps the whole session at 30 days
  token_hash     BINARY(32)      NOT NULL,                    -- SHA-256 of the opaque token
  expires_at     DATETIME(6)     NOT NULL,
  revoked_at     DATETIME(6)     NULL,
  replaced_by_id BIGINT NULL,
  created_at     DATETIME(6)     NOT NULL,
  CONSTRAINT uq_rt_hash UNIQUE (token_hash),
  CONSTRAINT fk_rt_user FOREIGN KEY (user_id) REFERENCES users(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE audit_logs (
  id BIGINT AUTO_INCREMENT PRIMARY KEY,
  actor_user_id BIGINT NOT NULL,
  action VARCHAR(50) NOT NULL,
  entity VARCHAR(50) NOT NULL,
  entity_id CHAR(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
  before_json JSON NULL,
  after_json JSON NULL,
  created_at DATETIME(6) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE INDEX ix_audit_actor ON audit_logs(actor_user_id);
CREATE INDEX ix_egifts_status_expiry ON egifts (status, expiry_date);
CREATE INDEX ix_orders_user_created ON orders (user_id, created_at);
CREATE INDEX ix_orders_status_reserved ON orders (status, reserved_until);
CREATE UNIQUE INDEX uq_payments_provider_txn ON payments (payment_method_id, provider_txn_id);
CREATE INDEX ix_batches_status ON ticket_batches (status, id);
CREATE INDEX ix_tickets_owner ON tickets (owner_phone, status);
CREATE INDEX ix_tickets_order ON tickets (order_id);
CREATE INDEX ix_redemptions_merchant ON redemptions (merchant_id, created_at);
CREATE INDEX ix_rt_family ON refresh_tokens (family_id);

-- Seed example methods: NULL means use the eGift's configured other discount.
INSERT INTO payment_methods (code, name, fixed_discount_percent, is_active) VALUES
('KBZPAY', 'KBZPay', 5.00, 1), ('OTHER', 'Other', NULL, 1);
