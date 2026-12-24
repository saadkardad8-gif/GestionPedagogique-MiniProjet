/* ============================================================================
   Gestion des activités pédagogiques d'un département
   Script 1/2 : création de la base et des 5 tables (SQL Server)
   Exécuter dans SSMS (connexion à (localdb)\MSSQLLocalDB ou à .\SQLEXPRESS).
   Le script est SANS DANGER : il ne crée que ce qui manque et ne supprime jamais
   de tables ni de données. Pour recharger les données de démonstration, exécuter
   seulement 02_donnees_demo.sql.
   ============================================================================ */
IF DB_ID(N'GestionPedagogique') IS NULL
    CREATE DATABASE GestionPedagogique;
GO
USE GestionPedagogique;
GO

/* ---------------------------------------------------------------- FILIERE */
IF OBJECT_ID(N'dbo.FILIERE', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FILIERE (
        IdFiliere   INT IDENTITY(1,1) NOT NULL,
        NomFiliere  NVARCHAR(100)     NOT NULL,
        CONSTRAINT PK_FILIERE      PRIMARY KEY (IdFiliere),
        CONSTRAINT UQ_FILIERE_Nom  UNIQUE (NomFiliere),
        CONSTRAINT CK_FILIERE_Nom  CHECK (LEN(LTRIM(RTRIM(NomFiliere))) > 0)
    );
END
GO

/* ------------------------------------------------------------- ENSEIGNANT */
IF OBJECT_ID(N'dbo.ENSEIGNANT', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ENSEIGNANT (
        IdEnseignant INT IDENTITY(1,1) NOT NULL,
        Nom          NVARCHAR(60)      NOT NULL,
        Prenom       NVARCHAR(60)      NOT NULL,
        Email        NVARCHAR(150)     NOT NULL,
        CONSTRAINT PK_ENSEIGNANT        PRIMARY KEY (IdEnseignant),
        CONSTRAINT UQ_ENSEIGNANT_Email  UNIQUE (Email),
        CONSTRAINT CK_ENSEIGNANT_Nom    CHECK (LEN(LTRIM(RTRIM(Nom))) > 0),
        CONSTRAINT CK_ENSEIGNANT_Prenom CHECK (LEN(LTRIM(RTRIM(Prenom))) > 0)
    );
END
GO

/* --------------------------------------------------------------- ETUDIANT */
IF OBJECT_ID(N'dbo.ETUDIANT', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ETUDIANT (
        IdEtudiant INT IDENTITY(1,1) NOT NULL,
        Nom        NVARCHAR(60)      NOT NULL,
        Prenom     NVARCHAR(60)      NOT NULL,
        Email      NVARCHAR(150)     NOT NULL,
        IdFiliere  INT               NOT NULL,
        CONSTRAINT PK_ETUDIANT        PRIMARY KEY (IdEtudiant),
        CONSTRAINT UQ_ETUDIANT_Email  UNIQUE (Email),
        CONSTRAINT CK_ETUDIANT_Nom    CHECK (LEN(LTRIM(RTRIM(Nom))) > 0),
        CONSTRAINT CK_ETUDIANT_Prenom CHECK (LEN(LTRIM(RTRIM(Prenom))) > 0),
        /* NO ACTION : on ne supprime pas une filière qui contient des étudiants */
        CONSTRAINT FK_ETUDIANT_FILIERE FOREIGN KEY (IdFiliere)
            REFERENCES dbo.FILIERE (IdFiliere) ON DELETE NO ACTION,
        INDEX IX_ETUDIANT_IdFiliere (IdFiliere)
    );
END
GO

/* ----------------------------------------------------------------- MODULE */
IF OBJECT_ID(N'dbo.MODULE', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MODULE (
        IdModule      INT IDENTITY(1,1) NOT NULL,
        Intitule      NVARCHAR(150)     NOT NULL,
        VolumeHoraire INT               NOT NULL,
        IdEnseignant  INT               NOT NULL,
        CONSTRAINT PK_MODULE           PRIMARY KEY (IdModule),
        CONSTRAINT CK_MODULE_Intitule  CHECK (LEN(LTRIM(RTRIM(Intitule))) > 0),
        CONSTRAINT CK_MODULE_Volume    CHECK (VolumeHoraire > 0),          -- règle 5
        CONSTRAINT FK_MODULE_ENSEIGNANT FOREIGN KEY (IdEnseignant)
            REFERENCES dbo.ENSEIGNANT (IdEnseignant) ON DELETE NO ACTION,
        INDEX IX_MODULE_IdEnseignant (IdEnseignant)
    );
END
GO

/* ------------------------------------------------------------ INSCRIPTION */
IF OBJECT_ID(N'dbo.INSCRIPTION', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.INSCRIPTION (
        IdInscription      INT IDENTITY(1,1) NOT NULL,
        IdEtudiant         INT               NOT NULL,
        IdModule           INT               NOT NULL,
        AnneeUniversitaire NVARCHAR(9)       NOT NULL,                     -- ex. 2026-2027
        CONSTRAINT PK_INSCRIPTION PRIMARY KEY (IdInscription),
        CONSTRAINT CK_INSCRIPTION_Annee
            CHECK (AnneeUniversitaire LIKE '[0-9][0-9][0-9][0-9]-[0-9][0-9][0-9][0-9]'),
        CONSTRAINT FK_INSCRIPTION_ETUDIANT FOREIGN KEY (IdEtudiant)
            REFERENCES dbo.ETUDIANT (IdEtudiant) ON DELETE NO ACTION,
        CONSTRAINT FK_INSCRIPTION_MODULE FOREIGN KEY (IdModule)
            REFERENCES dbo.MODULE (IdModule) ON DELETE NO ACTION,
        /* règle 4 : pas de doublon étudiant + module + année */
        CONSTRAINT UQ_INSCRIPTION_Etudiant_Module_Annee
            UNIQUE (IdEtudiant, IdModule, AnneeUniversitaire),
        INDEX IX_INSCRIPTION_IdModule (IdModule)
    );
END
GO

PRINT N'Base GestionPedagogique prête : tables manquantes créées, aucune suppression.';
GO
