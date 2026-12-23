-- Run once on an existing database. E.164 permits 15 digits plus the leading +.
ALTER TABLE users MODIFY COLUMN phone VARCHAR(16) NOT NULL;
ALTER TABLE orders
    MODIFY COLUMN buyer_phone VARCHAR(16) NOT NULL,
    MODIFY COLUMN recipient_phone VARCHAR(16) NOT NULL;
ALTER TABLE tickets MODIFY COLUMN owner_phone VARCHAR(16) NOT NULL;
