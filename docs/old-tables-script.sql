-- Migrix legacy views for NS20251 → Yusr migration
-- Column aliases match docs/guids import templates (camelCase headers).
-- Run once on the legacy SQL Server database before using Migrix profiles.

USE [NS20251];
GO

-- =============================================================================
-- GL Account Chart  →  docs/guids/COA-Import-Guide.md
-- =============================================================================
IF OBJECT_ID(N'dbo.vw_Migrix_GlAccounts', N'V') IS NOT NULL
    DROP VIEW dbo.vw_Migrix_GlAccounts;
GO

CREATE VIEW dbo.vw_Migrix_GlAccounts AS
SELECT
    a.A_PARENT                        AS parentAccountNumber,
    a.A_CODE                          AS accountNumber,
    a.A_NAME                          AS nameAr,
    CAST(NULL AS NVARCHAR(100))       AS nameEn,
    CASE a.A_S_M
        WHEN 1 THEN N'DEBIT'
        WHEN 2 THEN N'CREDIT'
        ELSE N'DEBIT_CREDIT'
    END                               AS accountNature,
    a.A_LEVEL                         AS level,
    COALESCE(NULLIF(RTRIM(CAST(a.A_GROUPING AS NVARCHAR(50))), N''), N'OTHER') AS [group],
    COALESCE(NULLIF(RTRIM(CAST(a.CLASS_NO AS NVARCHAR(50))), N''), N'OTHER') AS classification,
    CASE WHEN EXISTS (
        SELECT 1 FROM dbo.NS_GL_ACCOUNT c WHERE c.A_PARENT = a.A_CODE
    ) THEN 1 ELSE 0 END               AS isParent
FROM dbo.NS_GL_ACCOUNT a;
GO

-- =============================================================================
-- Tax Categories
-- =============================================================================
IF OBJECT_ID(N'dbo.vw_Migrix_TaxCategories', N'V') IS NOT NULL
    DROP VIEW dbo.vw_Migrix_TaxCategories;
GO

CREATE VIEW dbo.vw_Migrix_TaxCategories AS
SELECT
    v.VAT_CAT_CODE                    AS code,
    v.VAT_CAT_LNAME                   AS nameAr,
    v.VAT_CAT_FNAME                   AS nameEn,
    v.VAT_CAT_RATE                    AS rate,
    CASE WHEN v.VAT_CAT_IS_DEFULT = 1 THEN 1 ELSE 0 END AS isDefault
FROM dbo.NS_ADM_VAT_CATEGORY v;
GO

-- =============================================================================
-- Units of Measure
-- =============================================================================
IF OBJECT_ID(N'dbo.vw_Migrix_Units', N'V') IS NOT NULL
    DROP VIEW dbo.vw_Migrix_Units;
GO

CREATE VIEW dbo.vw_Migrix_Units AS
SELECT
    m.ITM_UNT                         AS code,
    m.MEASURE_NAME                    AS nameAr,
    CAST(NULL AS NVARCHAR(100))       AS nameEn
FROM dbo.NS_INV_MEASUREMENT m;
GO

-- =============================================================================
-- Product Groups / Categories
-- =============================================================================
IF OBJECT_ID(N'dbo.vw_Migrix_ProductGroups', N'V') IS NOT NULL
    DROP VIEW dbo.vw_Migrix_ProductGroups;
GO

CREATE VIEW dbo.vw_Migrix_ProductGroups AS
SELECT
    g.G_CODE                          AS code,
    g.G_A_NAME                        AS nameAr,
    g.G_PARENT                        AS parentCode,
    g.G_LEVEL                         AS level
FROM dbo.NS_INV_MAIN_GROUP_DETAILS g;
GO

-- =============================================================================
-- Warehouses (Stores)
-- =============================================================================
IF OBJECT_ID(N'dbo.vw_Migrix_Warehouses', N'V') IS NOT NULL
    DROP VIEW dbo.vw_Migrix_Warehouses;
GO

CREATE VIEW dbo.vw_Migrix_Warehouses AS
SELECT
    w.W_CODE                          AS code,
    w.W_NAME                          AS nameAr,
    CAST(NULL AS NVARCHAR(100))       AS nameEn,
    b.BRN_LNAME                       AS branchName
FROM dbo.NS_INV_WAREHOUSE_DETAILS w
LEFT JOIN dbo.NS_ADM_S_BRN b ON b.BRN_NO = w.BRN_NO;
GO

-- =============================================================================
-- Branches (manual reference Excel — no BulkDataType)
-- =============================================================================
IF OBJECT_ID(N'dbo.vw_Migrix_Branches', N'V') IS NOT NULL
    DROP VIEW dbo.vw_Migrix_Branches;
GO

CREATE VIEW dbo.vw_Migrix_Branches AS
SELECT
    b.BRN_NO                          AS code,
    b.BRN_LNAME                       AS nameAr,
    b.BRN_F_NAME                      AS nameEn,
    b.BRN_PHONE_1                     AS phone,
    b.BRN_L_ADDRESS                   AS addressAr,
    b.BRN_F_ADDRESS                   AS addressEn,
    b.Tax_Number                      AS taxNumber,
    b.LOCAL_CURRENCY                  AS localCurrency
FROM dbo.NS_ADM_S_BRN b;
GO

-- =============================================================================
-- Customers  →  docs/guids/Customers_Import_Instructions.md
-- =============================================================================
IF OBJECT_ID(N'dbo.vw_Migrix_Customers', N'V') IS NOT NULL
    DROP VIEW dbo.vw_Migrix_Customers;
GO

CREATE VIEW dbo.vw_Migrix_Customers AS
SELECT
    c.C_A_NAME                        AS nameAr,
    c.C_E_NAME                        AS nameEn,
    CAST(N'SA' AS NVARCHAR(2))        AS countryCode,
    c.C_PHONE                         AS phone,
    c.C_TAX_NUMBER                    AS vatRegistrationNumber,
    c.C_A_NAME                        AS vatRegistrationName,
    c.C_ID_NUMBER                     AS nationalId,
    c.CustomerStreetName              AS street,
    c.CustomerAdditionalStreetName    AS additionalStreet,
    c.CustomerBuildingNumber          AS buildingNumber,
    c.CustomerCitySubdivisionName     AS district,
    c.CustomerCityName                AS city,
    c.CustomerPostalZone              AS postalCode,
    c.CustomerCountrySubentity        AS region,
    CASE WHEN c.SELL_LIMIT > 0
        THEN N'حد بيع: ' + CAST(c.SELL_LIMIT AS NVARCHAR(50))
        ELSE NULL END                 AS note
FROM dbo.NS_AR_CUSTOMER c;
GO

-- =============================================================================
-- Vendors  →  docs/guids/Vendors_Import_Instructions.md
-- =============================================================================
IF OBJECT_ID(N'dbo.vw_Migrix_Vendors', N'V') IS NOT NULL
    DROP VIEW dbo.vw_Migrix_Vendors;
GO

CREATE VIEW dbo.vw_Migrix_Vendors AS
SELECT
    v.V_A_NAME                        AS nameAr,
    v.V_E_NAME                        AS nameEn,
    CAST(N'SA' AS NVARCHAR(2))        AS countryCode,
    v.V_PHONE                         AS phone,
    v.V_TAX_CODE                      AS vatRegistrationNumber,
    v.V_A_NAME                        AS vatRegistrationName,
    v.VendorStreetName                AS street,
    v.VendorAdditionalStreetName      AS additionalStreet,
    v.VendorBuildingNumber            AS buildingNumber,
    v.VendorCitySubdivisionName       AS district,
    v.VendorCityName                  AS city,
    v.VendorPostalZone                AS postalCode,
    v.VendorCountrySubentity          AS region,
    CASE WHEN v.INACTIVE_PUR = 1
        THEN N'غير نشط للشراء'
        ELSE NULL END                 AS note
FROM dbo.NS_AP_V_DETAILS v;
GO

-- =============================================================================
-- Products  →  docs/guids/Products_Import_Instructions.md
-- Row: product × unit × price level (salesPrice)
-- =============================================================================
IF OBJECT_ID(N'dbo.vw_Migrix_Products', N'V') IS NOT NULL
    DROP VIEW dbo.vw_Migrix_Products;
GO

CREATE VIEW dbo.vw_Migrix_Products AS
SELECT
    m.I_CODE                          AS code,
    m.I_NAME                          AS nameAr,
    m.I_E_NAME                        AS nameEn,
    m.I_DESC                          AS descriptionAr,
    CAST(N'Product' AS NVARCHAR(20))  AS productType,
    v.VAT_CAT_CODE                    AS taxCategoryCode,
    v.VAT_CAT_LNAME                   AS taxCategoryName,
    v.VAT_CAT_RATE                    AS taxRate,
    g.G_A_NAME                        AS groupName,
    stk.InitialCost                   AS initialCost,
    stk.OpeningStock                  AS openingStock,
    m.DIS_PER                         AS discountRate,
    CASE WHEN m.IsActive = 1 THEN 1 ELSE 0 END AS isActiveForSales,
    COALESCE(NULLIF(RTRIM(meas.MEASURE_NAME), N''), d.ITM_UNT) AS unitNameAr,
    CAST(NULL AS NVARCHAR(100))       AS unitNameEn,
    d.P_SIZE                          AS unitSize,
    bc.BARCODE                        AS barcode,
    CAST(0 AS BIT)                    AS withTax,
    pr.I_PRICE                        AS salesPrice
FROM dbo.NS_INV_ITM_MST m
INNER JOIN dbo.NS_INV_ITM_DTL d
    ON d.I_CODE = m.I_CODE AND d.INACTIVE = 0
LEFT JOIN dbo.NS_INV_MEASUREMENT meas
    ON meas.ITM_UNT = d.ITM_UNT
LEFT JOIN dbo.NS_INV_MAIN_GROUP_DETAILS g
    ON g.G_CODE = m.G_CODE
LEFT JOIN dbo.NS_ADM_VAT_CATEGORY v
    ON v.VAT_CAT_CODE = m.VAT_CAT_CODE
OUTER APPLY (
    SELECT TOP 1 bc2.BARCODE
    FROM dbo.NS_INV_ITM_UNT_BARCODE bc2
    WHERE bc2.I_CODE = d.I_CODE AND bc2.ITM_UNT = d.ITM_UNT
    ORDER BY bc2.BARCODE
) bc
LEFT JOIN dbo.NS_INV_ITEM_PRICE pr
    ON pr.I_CODE = d.I_CODE AND pr.ITM_UNT = d.ITM_UNT
LEFT JOIN (
    SELECT
        s.I_CODE,
        s.ITM_UNT,
        SUM(s.AVL_QTY * s.P_SIZE)     AS openingStock,
        MAX(s.PRIMARY_COST)           AS initialCost
    FROM dbo.NS_INV_ITM_WCODE s
    WHERE s.INACTIVE = 0
    GROUP BY s.I_CODE, s.ITM_UNT
) stk ON stk.I_CODE = d.I_CODE AND stk.ITM_UNT = d.ITM_UNT;
GO

-- =============================================================================
-- Opening Inventory (optional)  →  docs/guids/Opening_Inventory_Import_Instructions.md
-- =============================================================================
IF OBJECT_ID(N'dbo.vw_Migrix_OpeningInventory', N'V') IS NOT NULL
    DROP VIEW dbo.vw_Migrix_OpeningInventory;
GO

CREATE VIEW dbo.vw_Migrix_OpeningInventory AS
SELECT
    s.I_CODE                          AS productCode,
    bc.BARCODE                        AS barcode,
    s.P_SIZE                          AS unitSize,
    s.AVL_QTY                         AS quantity,
    s.PRIMARY_COST                    AS costAmount,
    w.W_NAME                          AS storeName
FROM dbo.NS_INV_ITM_WCODE s
INNER JOIN dbo.NS_INV_WAREHOUSE_DETAILS w ON w.W_CODE = s.W_CODE
OUTER APPLY (
    SELECT TOP 1 bc2.BARCODE
    FROM dbo.NS_INV_ITM_UNT_BARCODE bc2
    WHERE bc2.I_CODE = s.I_CODE AND bc2.ITM_UNT = s.ITM_UNT
    ORDER BY bc2.BARCODE
) bc
WHERE s.INACTIVE = 0 AND s.AVL_QTY <> 0;
GO
