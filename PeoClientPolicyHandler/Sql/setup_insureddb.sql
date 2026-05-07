-- ============================================================
-- PEO/Client Prototype – Database Setup Script
-- Target DB: InsuredDb  (SQL Server / LocalDB)
-- Run this once to create tables and seed sample policies.
-- ============================================================

USE master;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'InsuredDb')
    CREATE DATABASE InsuredDb;
GO

USE InsuredDb;
GO

-- ── POLICY ────────────────────────────────────────────────────────────────
IF OBJECT_ID('WCLOCNAM_PEO_FLAGS', 'U') IS NOT NULL DROP TABLE WCLOCNAM_PEO_FLAGS;
IF OBJECT_ID('TRANSACTION_WCLOCNAM', 'U') IS NOT NULL DROP TABLE TRANSACTION_WCLOCNAM;
IF OBJECT_ID('PEO_DETAIL', 'U') IS NOT NULL DROP TABLE PEO_DETAIL;
IF OBJECT_ID('PEO_MASTER', 'U') IS NOT NULL DROP TABLE PEO_MASTER;
IF OBJECT_ID('POLICY', 'U') IS NOT NULL DROP TABLE POLICY;
GO

CREATE TABLE POLICY
(
    policy_number       VARCHAR(20)  NOT NULL PRIMARY KEY,
    policy_holder       VARCHAR(100) NOT NULL,
    line_of_business    VARCHAR(10)  NOT NULL DEFAULT 'WC',
    emp_leasing_type_code TINYINT    NULL,           -- Story 1: General Tab field
    eff_date            DATE         NOT NULL,
    exp_date            DATE         NOT NULL
);
GO

-- ── PEO_MASTER ────────────────────────────────────────────────────────────
CREATE TABLE PEO_MASTER
(
    peo_id          INT          NOT NULL IDENTITY(1,1) PRIMARY KEY,
    master_policy   VARCHAR(20)  NOT NULL,
    description     VARCHAR(200) NOT NULL,
    rules           TINYINT      NOT NULL,   -- Employee Leasing Type Code (1-8)
    chain_id        VARCHAR(20)  NULL,
    CONSTRAINT FK_PEOMASTER_POLICY FOREIGN KEY (master_policy) REFERENCES POLICY(policy_number)
);
GO

-- ── PEO_DETAIL ────────────────────────────────────────────────────────────
CREATE TABLE PEO_DETAIL
(
    peo_detail_id   INT         NOT NULL IDENTITY(1,1) PRIMARY KEY,
    peo_id          INT         NOT NULL,
    master_policy   VARCHAR(20) NOT NULL,
    client_policy   VARCHAR(20) NOT NULL,
    rules           TINYINT     NOT NULL,   -- Employee Leasing Type Code for this client
    chain_id        VARCHAR(20) NULL,
    CONSTRAINT FK_PEODETAIL_MASTER  FOREIGN KEY (peo_id)       REFERENCES PEO_MASTER(peo_id),
    CONSTRAINT FK_PEODETAIL_MPOLICY FOREIGN KEY (master_policy) REFERENCES POLICY(policy_number),
    CONSTRAINT FK_PEODETAIL_CPOLICY FOREIGN KEY (client_policy) REFERENCES POLICY(policy_number)
);
GO

-- ── TRANSACTION_WCLOCNAM ──────────────────────────────────────────────────
-- Named Insureds and Locations on a policy.
-- loc_type: 'N' = Named Insured, 'L' = Location, 'P' = PEO/Client Named Insured
CREATE TABLE TRANSACTION_WCLOCNAM
(
    wclocnam_id     INT          NOT NULL IDENTITY(1,1) PRIMARY KEY,
    policy_number   VARCHAR(20)  NOT NULL,
    loc_type        CHAR(1)      NOT NULL,   -- 'N', 'L', 'P'
    loc             CHAR(3)      NOT NULL,   -- '001', '002', ...
    loctypenum      VARCHAR(10)  NOT NULL,   -- '001N', '001L', '001P'
    insured_name    VARCHAR(200) NOT NULL,
    CONSTRAINT FK_WCLOCNAM_POLICY FOREIGN KEY (policy_number) REFERENCES POLICY(policy_number),
    CONSTRAINT UQ_WCLOCNAM_KEY UNIQUE (policy_number, loctypenum)
);
GO

-- ── WCLOCNAM_PEO_FLAGS ────────────────────────────────────────────────────
-- Story 2: PEO_Name_Type ('P' or 'C') for single-policy PEO/Client structures.
-- Keyed on policy_number + loctypenum (matches TRANSACTION_WCLOCNAM).
CREATE TABLE WCLOCNAM_PEO_FLAGS
(
    peo_flag_id     INT         NOT NULL IDENTITY(1,1) PRIMARY KEY,
    policy_number   VARCHAR(20) NOT NULL,
    loctypenum      VARCHAR(10) NOT NULL,
    peo_name_type   CHAR(1)     NOT NULL,   -- 'P' = PEO, 'C' = Client
    created_by      VARCHAR(50) NOT NULL DEFAULT 'system',
    created_dt      DATETIME    NOT NULL DEFAULT GETUTCDATE(),
    updated_by      VARCHAR(50) NULL,
    updated_dt      DATETIME    NULL,
    CONSTRAINT FK_PEOFLAG_WCLOCNAM FOREIGN KEY (policy_number, loctypenum)
        REFERENCES TRANSACTION_WCLOCNAM(policy_number, loctypenum),
    CONSTRAINT UQ_PEOFLAG_KEY UNIQUE (policy_number, loctypenum),
    CONSTRAINT CK_PEONAMETYPE CHECK (peo_name_type IN ('P','C'))
);
GO

-- ============================================================
-- SAMPLE DATA
-- ============================================================

-- ── 3 Policies ────────────────────────────────────────────────────────────

-- Policy A: PEO Master (managed by PEO engine – read-only in UI)
INSERT INTO POLICY (policy_number, policy_holder, line_of_business, eff_date, exp_date)
VALUES ('WC-2024-001', 'Acme Staffing Solutions Inc.', 'WC', '2024-01-01', '2025-01-01');

-- Policy B: PEO Client of WC-2024-001 (also managed by engine)
INSERT INTO POLICY (policy_number, policy_holder, line_of_business, eff_date, exp_date)
VALUES ('WC-2024-002', 'Riverside Manufacturing LLC', 'WC', '2024-01-01', '2025-01-01');

-- Policy C: Single-policy PEO/Client (no PEO_MASTER/DETAIL – fully editable)
INSERT INTO POLICY (policy_number, policy_holder, line_of_business, eff_date, exp_date)
VALUES ('WC-2024-003', 'BlueSky Temp Services', 'WC', '2024-03-01', '2025-03-01');

-- Policy D: Another single-policy (editable)
INSERT INTO POLICY (policy_number, policy_holder, line_of_business, eff_date, exp_date)
VALUES ('WC-2024-004', 'Metro Leasing Partners', 'WC', '2024-06-01', '2025-06-01');
GO

-- ── PEO Master record for Policy A ────────────────────────────────────────
INSERT INTO PEO_MASTER (master_policy, description, rules)
VALUES ('WC-2024-001', 'Acme Staffing Solutions Inc.', 4);   -- Code 4 = Staff Leasing
GO

-- ── PEO Detail: links Policy B as a client of Policy A ────────────────────
INSERT INTO PEO_DETAIL (peo_id, master_policy, client_policy, rules)
SELECT peo_id, 'WC-2024-001', 'WC-2024-002', 4
FROM PEO_MASTER WHERE master_policy = 'WC-2024-001';
GO

-- ── Named Insureds / Locations ─────────────────────────────────────────────

-- Policy A (master) – standard named insured + location
INSERT INTO TRANSACTION_WCLOCNAM (policy_number, loc_type, loc, loctypenum, insured_name)
VALUES
    ('WC-2024-001', 'N', '001', '001N', 'Acme Staffing Solutions Inc.'),
    ('WC-2024-001', 'L', '001', '001L', '100 Industrial Blvd, Springfield');

-- Policy B (client) – PEO-type named insured
INSERT INTO TRANSACTION_WCLOCNAM (policy_number, loc_type, loc, loctypenum, insured_name)
VALUES
    ('WC-2024-002', 'P', '001', '001P', 'Riverside Manufacturing LLC'),
    ('WC-2024-002', 'L', '001', '001L', '200 River Rd, Riverside'),
    ('WC-2024-002', 'N', '002', '002N', 'Riverside Admin Group');

-- Policy C (single-policy PEO/Client) – two named insureds, both type 'P' (PEO/Client)
INSERT INTO TRANSACTION_WCLOCNAM (policy_number, loc_type, loc, loctypenum, insured_name)
VALUES
    ('WC-2024-003', 'P', '001', '001P', 'BlueSky Temp Services'),
    ('WC-2024-003', 'P', '002', '002P', 'BlueSky Client Co.'),
    ('WC-2024-003', 'L', '001', '001L', '300 Sky Ave, Cloudville');

-- Policy D (single-policy PEO/Client) – standard named insureds (user will set P/C)
INSERT INTO TRANSACTION_WCLOCNAM (policy_number, loc_type, loc, loctypenum, insured_name)
VALUES
    ('WC-2024-004', 'N', '001', '001N', 'Metro Leasing Partners'),
    ('WC-2024-004', 'N', '002', '002N', 'Metro Client Group'),
    ('WC-2024-004', 'L', '001', '001L', '400 Metro Pkwy, Downtown');

GO

-- ── Pre-seed one PEO flag on Policy C ──────────────────────────────────────
INSERT INTO WCLOCNAM_PEO_FLAGS (policy_number, loctypenum, peo_name_type, created_by)
VALUES ('WC-2024-003', '001P', 'P', 'system');
GO

-- ── Setup LEASING_CODE_TRANSACTIONS ──────────────────────────────────────
IF NOT EXISTS (
    SELECT 1 FROM sys.tables
    WHERE object_id = OBJECT_ID(N'LEASING_CODE_TRANSACTIONS')
)
BEGIN
    CREATE TABLE LEASING_CODE_TRANSACTIONS (
        transaction_id    INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        policy_number     VARCHAR(20)   NOT NULL,
        change_source     VARCHAR(20)   NOT NULL,
        old_code          TINYINT       NULL,
        new_code          TINYINT       NOT NULL,
        reason            VARCHAR(500)  NULL,
        changed_by        VARCHAR(100)  NOT NULL,
        changed_dt        DATETIME2     NOT NULL,
        peo_role_snapshot VARCHAR(20)   NULL,
        CONSTRAINT FK_LeasingCodeTx_Policy
            FOREIGN KEY (policy_number)
            REFERENCES POLICY (policy_number)
    );
    CREATE INDEX IX_LeasingCodeTx_PolicyDt
        ON LEASING_CODE_TRANSACTIONS (policy_number, changed_dt);
END

GO

-- ============================================================
-- Quick verification
-- ============================================================
SELECT p.policy_number, p.policy_holder,
       CASE
           WHEN pm.master_policy IS NOT NULL THEN 'PEO Master'
           WHEN pd.client_policy IS NOT NULL THEN 'PEO Client'
           ELSE 'Single-Policy PEO/Client'
       END AS peo_role,
       COALESCE(pd.rules, pm.rules, p.emp_leasing_type_code) AS effective_leasing_code
FROM POLICY p
LEFT JOIN PEO_MASTER pm ON pm.master_policy = p.policy_number
LEFT JOIN PEO_DETAIL pd ON pd.client_policy = p.policy_number
ORDER BY p.policy_number;
GO
