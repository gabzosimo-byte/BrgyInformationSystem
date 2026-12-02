/* =========================================================================
   BarangayDB schema - Barangay Information Management System (BIMS)

   Matches the live database column list (ActivityLog, DocumentRequests,
   DocumentTypes, Households, Residents, Settings, Users).

   SAFE TO RE-RUN:
   - Creates a table only if it does not exist yet.
   - Adds a column only if it is missing (existing data is never changed).
   - Seeds rows only into empty tables.

   Run in SSMS against (localdb)\MSSQLLocalDB.
   ========================================================================= */

IF DB_ID(N'BarangayDB') IS NULL
    CREATE DATABASE BarangayDB;
GO

USE BarangayDB;
GO

/* ---------- Users (login accounts) ---------- */
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users (
        UserID        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        Username      NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Users_Username UNIQUE,
        Password      NVARCHAR(255) NOT NULL,   -- password hash for new accounts
        Role          NVARCHAR(20)  NOT NULL
            CONSTRAINT CK_Users_Role CHECK (Role IN (N'Administrator', N'Staff', N'Resident')),
        FullName      NVARCHAR(150) NULL,
        Email         NVARCHAR(150) NULL,
        ContactNumber NVARCHAR(20)  NULL,
        IsActive      BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
        CreatedAt     DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSDATETIME())
    );
END
GO

IF COL_LENGTH(N'dbo.Users', N'CreatedAt') IS NULL
    ALTER TABLE dbo.Users ADD CreatedAt DATETIME2 NOT NULL
        CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSDATETIME());
GO

/* ---------- Households ---------- */
IF OBJECT_ID(N'dbo.Households', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Households (
        HouseholdID     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Households PRIMARY KEY,
        HouseholdNumber NVARCHAR(20)  NOT NULL CONSTRAINT UQ_Households_Number UNIQUE,
        Address         NVARCHAR(255) NULL,
        DateCreated     DATETIME2 NOT NULL CONSTRAINT DF_Households_DateCreated DEFAULT (SYSDATETIME())
    );
END
GO

/* ---------- Residents ---------- */
IF OBJECT_ID(N'dbo.Residents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Residents (
        ResidentID       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Residents PRIMARY KEY,
        FirstName        NVARCHAR(75)  NOT NULL,
        MiddleName       NVARCHAR(75)  NULL,
        LastName         NVARCHAR(75)  NOT NULL,
        Suffix           NVARCHAR(10)  NULL,
        Sex              NVARCHAR(10)  NULL,
        DateOfBirth      DATE          NULL,
        CivilStatus      NVARCHAR(20)  NULL,
        Nationality      NVARCHAR(50)  NULL,
        Occupation       NVARCHAR(100) NULL,
        ContactNumber    NVARCHAR(20)  NULL,
        Email            NVARCHAR(150) NULL,
        Address          NVARCHAR(255) NULL,
        IsPWD            BIT NOT NULL CONSTRAINT DF_Residents_IsPWD DEFAULT (0),
        HouseholdID      INT NULL CONSTRAINT FK_Residents_Households REFERENCES dbo.Households(HouseholdID),
        UserID           INT NULL CONSTRAINT FK_Residents_Users REFERENCES dbo.Users(UserID),
        RegistrationDate DATETIME2 NOT NULL CONSTRAINT DF_Residents_RegDate DEFAULT (SYSDATETIME()),
        IsArchived       BIT NOT NULL CONSTRAINT DF_Residents_IsArchived DEFAULT (0)
    );
END
GO

/* ---------- Document types ---------- */
IF OBJECT_ID(N'dbo.DocumentTypes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DocumentTypes (
        DocumentTypeID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DocumentTypes PRIMARY KEY,
        Name           NVARCHAR(100) NOT NULL CONSTRAINT UQ_DocumentTypes_Name UNIQUE,
        Description    NVARCHAR(500) NULL
    );
END
GO

/* ---------- Document requests ----------
   Status flow: Pending -> Approved -> Processing -> Ready -> Released
                Pending -> Rejected                                   */
IF OBJECT_ID(N'dbo.DocumentRequests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DocumentRequests (
        RequestID          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DocumentRequests PRIMARY KEY,
        ResidentID         INT NOT NULL CONSTRAINT FK_DocReq_Residents REFERENCES dbo.Residents(ResidentID),
        DocumentTypeID     INT NOT NULL CONSTRAINT FK_DocReq_DocTypes REFERENCES dbo.DocumentTypes(DocumentTypeID),
        Purpose            NVARCHAR(255) NULL,
        Status             NVARCHAR(20)  NOT NULL CONSTRAINT DF_DocReq_Status DEFAULT (N'Pending')
            CONSTRAINT CK_DocReq_Status CHECK (Status IN (N'Pending', N'Approved', N'Rejected',
                                                          N'Processing', N'Ready', N'Released')),
        DateRequested      DATETIME2 NOT NULL CONSTRAINT DF_DocReq_DateRequested DEFAULT (SYSDATETIME()),
        Remarks            NVARCHAR(500) NULL,
        RejectionReason    NVARCHAR(500) NULL,
        ProcessingNotes    NVARCHAR(500) NULL,
        CompletionNotes    NVARCHAR(500) NULL,
        DateReady          DATETIME2 NULL,
        ReleasedTo         NVARCHAR(150) NULL,
        ReleaseNotes       NVARCHAR(500) NULL,
        DateReleased       DATETIME2 NULL,
        CertificateNo      NVARCHAR(30)  NULL,
        DateIssued         DATE NULL,
        ProcessedByUserID  INT NULL CONSTRAINT FK_DocReq_ProcessedBy REFERENCES dbo.Users(UserID),
        ApprovedByUserID   INT NULL CONSTRAINT FK_DocReq_ApprovedBy REFERENCES dbo.Users(UserID)
    );
END
GO

/* Columns that may be missing on an older database. Each one is added only if absent. */
IF COL_LENGTH(N'dbo.DocumentRequests', N'ReleasedTo') IS NULL
    ALTER TABLE dbo.DocumentRequests ADD ReleasedTo NVARCHAR(150) NULL;
IF COL_LENGTH(N'dbo.DocumentRequests', N'CertificateNo') IS NULL
    ALTER TABLE dbo.DocumentRequests ADD CertificateNo NVARCHAR(30) NULL;
IF COL_LENGTH(N'dbo.DocumentRequests', N'DateIssued') IS NULL
    ALTER TABLE dbo.DocumentRequests ADD DateIssued DATE NULL;
GO

/* ---------- Activity log ---------- */
IF OBJECT_ID(N'dbo.ActivityLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ActivityLog (
        LogID   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ActivityLog PRIMARY KEY,
        UserID  INT NULL CONSTRAINT FK_ActivityLog_Users REFERENCES dbo.Users(UserID),
        Action  NVARCHAR(50)  NOT NULL,
        Details NVARCHAR(500) NULL,
        LogTime DATETIME2 NOT NULL CONSTRAINT DF_ActivityLog_LogTime DEFAULT (SYSDATETIME())
    );
END
GO

/* ---------- Settings (one row: barangay details used on certificates) ---------- */
IF OBJECT_ID(N'dbo.Settings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Settings (
        SettingID            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Settings PRIMARY KEY,
        BarangayName         NVARCHAR(150) NULL,
        MunicipalityCity     NVARCHAR(150) NULL,
        Province             NVARCHAR(150) NULL,
        ContactNumber        NVARCHAR(20)  NULL,
        Email                NVARCHAR(150) NULL,
        DocumentNumberPrefix NVARCHAR(20)  NULL,
        LogoPath             NVARCHAR(255) NULL
    );
END
GO

/* ---------- Indexes ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DocReq_Status')
    CREATE INDEX IX_DocReq_Status ON dbo.DocumentRequests(Status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.DocumentRequests')
               AND name = N'IX_DocReq_CertificateNo')
    CREATE UNIQUE INDEX IX_DocReq_CertificateNo ON dbo.DocumentRequests(CertificateNo)
        WHERE CertificateNo IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ActivityLog_LogTime')
    CREATE INDEX IX_ActivityLog_LogTime ON dbo.ActivityLog(LogTime DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Residents_IsArchived')
    CREATE INDEX IX_Residents_IsArchived ON dbo.Residents(IsArchived);
GO

/* Legacy UNIQUE constraints allow only one NULL. Keep the filtered unique
   index above for issued numbers and remove the older certificate-only rules. */
DECLARE @legacyName SYSNAME, @isConstraint BIT, @drop NVARCHAR(500);
DECLARE legacyCertificates CURSOR LOCAL FAST_FORWARD FOR
    SELECT i.name, i.is_unique_constraint
    FROM sys.indexes i
    JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1
    JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE i.object_id = OBJECT_ID(N'dbo.DocumentRequests')
      AND i.is_unique = 1 AND i.is_primary_key = 0 AND i.has_filter = 0
      AND c.name = N'CertificateNo'
      AND NOT EXISTS (SELECT 1 FROM sys.index_columns rest
                      WHERE rest.object_id = i.object_id AND rest.index_id = i.index_id AND rest.key_ordinal > 1);
OPEN legacyCertificates;
FETCH NEXT FROM legacyCertificates INTO @legacyName, @isConstraint;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @drop = CASE WHEN @isConstraint = 1 THEN
        N'ALTER TABLE dbo.DocumentRequests DROP CONSTRAINT ' + QUOTENAME(@legacyName)
        ELSE N'DROP INDEX ' + QUOTENAME(@legacyName) + N' ON dbo.DocumentRequests' END;
    EXEC sys.sp_executesql @drop;
    FETCH NEXT FROM legacyCertificates INTO @legacyName, @isConstraint;
END
CLOSE legacyCertificates;
DEALLOCATE legacyCertificates;
GO

/* ---------- Seed data (only into empty tables) ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.DocumentTypes)
BEGIN
    INSERT INTO dbo.DocumentTypes (Name) VALUES
        (N'Barangay Clearance'),
        (N'Certificate of Residency'),
        (N'Certificate of Indigency'),
        (N'Certificate of Scholarship'),
        (N'Certificate of No Pending Case');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Settings)
    INSERT INTO dbo.Settings (BarangayName, MunicipalityCity, Province, ContactNumber, Email,
                              DocumentNumberPrefix, LogoPath)
    VALUES (N'', N'', N'', N'', N'', N'BRGY', NULL);
GO

/* ---------- Add fields to fresh and existing databases ---------- */
IF COL_LENGTH(N'dbo.Users', N'RemovedAt') IS NULL
    ALTER TABLE dbo.Users ADD RemovedAt DATETIME2 NULL;
IF COL_LENGTH(N'dbo.DocumentRequests', N'ClearedAt') IS NULL
    ALTER TABLE dbo.DocumentRequests ADD ClearedAt DATETIME2 NULL;
IF COL_LENGTH(N'dbo.DocumentRequests', N'School') IS NULL
    ALTER TABLE dbo.DocumentRequests ADD School NVARCHAR(150) NULL;
IF COL_LENGTH(N'dbo.DocumentRequests', N'GradeLevel') IS NULL
    ALTER TABLE dbo.DocumentRequests ADD GradeLevel NVARCHAR(50) NULL;
IF COL_LENGTH(N'dbo.DocumentRequests', N'ScholarshipProgram') IS NULL
    ALTER TABLE dbo.DocumentRequests ADD ScholarshipProgram NVARCHAR(150) NULL;
IF COL_LENGTH(N'dbo.Residents', N'IsVoter') IS NULL
    ALTER TABLE dbo.Residents ADD IsVoter BIT NULL;
IF COL_LENGTH(N'dbo.Residents', N'DateArchived') IS NULL
    ALTER TABLE dbo.Residents ADD DateArchived DATETIME2 NULL;
IF COL_LENGTH(N'dbo.Residents', N'Photo') IS NULL
    ALTER TABLE dbo.Residents ADD Photo VARBINARY(MAX) NULL;
IF COL_LENGTH(N'dbo.Households', N'HeadResidentID') IS NULL
    ALTER TABLE dbo.Households ADD HeadResidentID INT NULL
        CONSTRAINT FK_Households_Head REFERENCES dbo.Residents(ResidentID);
IF COL_LENGTH(N'dbo.Settings', N'OfficeAddress') IS NULL
    ALTER TABLE dbo.Settings ADD OfficeAddress NVARCHAR(255) NULL;
IF COL_LENGTH(N'dbo.Settings', N'PaperFormat') IS NULL
    ALTER TABLE dbo.Settings ADD PaperFormat NVARCHAR(20) NULL;
IF COL_LENGTH(N'dbo.Settings', N'DocumentText') IS NULL
    ALTER TABLE dbo.Settings ADD DocumentText NVARCHAR(500) NULL;
GO

IF OBJECT_ID(N'dbo.StaffPermissions', N'U') IS NULL
    CREATE TABLE dbo.StaffPermissions (Module NVARCHAR(30) NOT NULL PRIMARY KEY, IsAllowed BIT NOT NULL);
GO

INSERT INTO dbo.StaffPermissions (Module, IsAllowed)
SELECT v.Module, 1 FROM (VALUES (N'Residents'), (N'Households'), (N'Requests'), (N'Reports')) v(Module)
WHERE NOT EXISTS (SELECT 1 FROM dbo.StaffPermissions p WHERE p.Module = v.Module);
GO

/* ---------- Saved print details for issued certificates ---------- */
IF OBJECT_ID(N'dbo.CertificateSnapshots', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CertificateSnapshots (
        RequestID INT NOT NULL CONSTRAINT PK_CertificateSnapshots PRIMARY KEY
            CONSTRAINT FK_CertificateSnapshots_Request REFERENCES dbo.DocumentRequests(RequestID),
        DocumentName NVARCHAR(100) NOT NULL,
        CertificateNo NVARCHAR(30) NOT NULL,
        DateIssued DATE NOT NULL,
        ResidentName NVARCHAR(250) NOT NULL,
        ResidentAddress NVARCHAR(255) NULL,
        Purpose NVARCHAR(255) NULL,
        School NVARCHAR(150) NULL,
        GradeLevel NVARCHAR(50) NULL,
        ScholarshipProgram NVARCHAR(150) NULL,
        BarangayName NVARCHAR(150) NULL,
        MunicipalityCity NVARCHAR(150) NULL,
        Province NVARCHAR(150) NULL,
        DocumentText NVARCHAR(500) NULL,
        PaperFormat NVARCHAR(20) NULL,
        Logo VARBINARY(MAX) NULL
    );
END
GO

/* ---------- Check: list the tables ---------- */
SELECT TABLE_NAME
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE'
ORDER BY TABLE_NAME;
GO
