/* ============================================================
   Employee Master - SQL Server schema (reference script)
   ------------------------------------------------------------
   The application creates this schema automatically on first run
   via EF Core (Database.EnsureCreated()). This hand-written script
   documents the same structure for review and manual setup.
   Target: SQL Server / LocalDB.
   ============================================================ */

IF DB_ID('EmployeeFormDb') IS NULL
    CREATE DATABASE EmployeeFormDb;
GO

USE EmployeeFormDb;
GO

IF OBJECT_ID('dbo.Educations', 'U') IS NOT NULL DROP TABLE dbo.Educations;
IF OBJECT_ID('dbo.Employees', 'U')  IS NOT NULL DROP TABLE dbo.Employees;
GO

CREATE TABLE dbo.Employees
(
    Id            INT IDENTITY(1,1) NOT NULL,
    EmployeeCode  NVARCHAR(20)  NOT NULL,   -- auto-generated, e.g. EMP0001
    FirstName     NVARCHAR(50)  NOT NULL,   -- letters only (enforced in app)
    MiddleName    NVARCHAR(50)  NULL,
    LastName      NVARCHAR(50)  NOT NULL,
    DateOfBirth   DATETIME2     NOT NULL,   -- >= 18 years, not future (enforced in app)
    Gender        NVARCHAR(10)  NOT NULL,   -- 'Male' | 'Female'
    ContactNo     NVARCHAR(10)  NOT NULL,   -- exactly 10 digits
    Email         NVARCHAR(150) NOT NULL,
    PhotoPath     NVARCHAR(260) NULL,       -- /uploads/<guid>.png|jpg
    EntryDate     DATETIME2     NOT NULL,   -- drives the report date-range filter
    CONSTRAINT PK_Employees PRIMARY KEY (Id)
);
GO

-- Business keys that block duplicate data.
CREATE UNIQUE INDEX IX_Employees_EmployeeCode ON dbo.Employees (EmployeeCode);
CREATE UNIQUE INDEX IX_Employees_ContactNo    ON dbo.Employees (ContactNo);
GO

CREATE TABLE dbo.Educations
(
    Id          INT IDENTITY(1,1) NOT NULL,
    EmployeeId  INT           NOT NULL,
    Degree      NVARCHAR(100) NOT NULL,
    PassingYear INT           NOT NULL,
    Percentage  DECIMAL(5,2)  NOT NULL,
    CONSTRAINT PK_Educations PRIMARY KEY (Id),
    CONSTRAINT FK_Educations_Employees
        FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees (Id) ON DELETE CASCADE
);
GO

CREATE INDEX IX_Educations_EmployeeId ON dbo.Educations (EmployeeId);
GO
