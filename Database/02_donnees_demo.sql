/* ============================================================================
   Script 2/2 : jeu de données de démonstration (fictives)
   À exécuter APRÈS 01_creation_base.sql. Rejouable : vide les tables puis les remplit.
   ============================================================================ */
USE GestionPedagogique;
GO

DELETE FROM dbo.INSCRIPTION;
DELETE FROM dbo.MODULE;
DELETE FROM dbo.ETUDIANT;
DELETE FROM dbo.ENSEIGNANT;
DELETE FROM dbo.FILIERE;
GO

/* Filières (Id 1 à 5) */
SET IDENTITY_INSERT dbo.FILIERE ON;
INSERT INTO dbo.FILIERE (IdFiliere, NomFiliere) VALUES
    (1, N'Génie logiciel'),
    (2, N'Réseaux et systèmes'),
    (3, N'Data science'),
    (4, N'Cybersécurité'),
    (5, N'Intelligence artificielle');
SET IDENTITY_INSERT dbo.FILIERE OFF;
GO

/* Enseignants (Id 1 à 8) */
SET IDENTITY_INSERT dbo.ENSEIGNANT ON;
INSERT INTO dbo.ENSEIGNANT (IdEnseignant, Nom, Prenom, Email) VALUES
    (1, N'Benali', N'Karim', N'karim.benali@univ-demo.ma'),
    (2, N'El Idrissi', N'Salma', N'salma.elidrissi@univ-demo.ma'),
    (3, N'Amrani', N'Youssef', N'youssef.amrani@univ-demo.ma'),
    (4, N'Cherkaoui', N'Nadia', N'nadia.cherkaoui@univ-demo.ma'),
    (5, N'Tazi', N'Hicham', N'hicham.tazi@univ-demo.ma'),
    (6, N'Berrada', N'Laila', N'laila.berrada@univ-demo.ma'),
    (7, N'Fassi', N'Omar', N'omar.fassi@univ-demo.ma'),
    (8, N'Lahlou', N'Imane', N'imane.lahlou@univ-demo.ma');
SET IDENTITY_INSERT dbo.ENSEIGNANT OFF;
GO

/* Étudiants (Id 1 à 24) */
SET IDENTITY_INSERT dbo.ETUDIANT ON;
INSERT INTO dbo.ETUDIANT (IdEtudiant, Nom, Prenom, Email, IdFiliere) VALUES
    (1, N'Alaoui', N'Yassine', N'yassine.alaoui@etu.univ-demo.ma', 1),
    (2, N'Bennani', N'Sara', N'sara.bennani@etu.univ-demo.ma', 1),
    (3, N'Chraibi', N'Mehdi', N'mehdi.chraibi@etu.univ-demo.ma', 1),
    (4, N'Daoudi', N'Hajar', N'hajar.daoudi@etu.univ-demo.ma', 1),
    (5, N'El Fassi', N'Anas', N'anas.elfassi@etu.univ-demo.ma', 1),
    (6, N'Ghazali', N'Meryem', N'meryem.ghazali@etu.univ-demo.ma', 2),
    (7, N'Haddad', N'Rachid', N'rachid.haddad@etu.univ-demo.ma', 2),
    (8, N'Idrissi', N'Zineb', N'zineb.idrissi@etu.univ-demo.ma', 2),
    (9, N'Jabri', N'Adil', N'adil.jabri@etu.univ-demo.ma', 2),
    (10, N'Kadiri', N'Lamia', N'lamia.kadiri@etu.univ-demo.ma', 2),
    (11, N'Lamrani', N'Soufiane', N'soufiane.lamrani@etu.univ-demo.ma', 3),
    (12, N'Mansouri', N'Kenza', N'kenza.mansouri@etu.univ-demo.ma', 3),
    (13, N'Naciri', N'Walid', N'walid.naciri@etu.univ-demo.ma', 3),
    (14, N'Ouazzani', N'Ikram', N'ikram.ouazzani@etu.univ-demo.ma', 3),
    (15, N'Oudghiri', N'Bilal', N'bilal.oudghiri@etu.univ-demo.ma', 3),
    (16, N'Qadiri', N'Hind', N'hind.qadiri@etu.univ-demo.ma', 4),
    (17, N'Rahmouni', N'Ayoub', N'ayoub.rahmouni@etu.univ-demo.ma', 4),
    (18, N'Sebti', N'Chaimae', N'chaimae.sebti@etu.univ-demo.ma', 4),
    (19, N'Tahiri', N'Reda', N'reda.tahiri@etu.univ-demo.ma', 4),
    (20, N'Uberti', N'Manon', N'manon.uberti@etu.univ-demo.ma', 4),
    (21, N'Zahidi', N'Nabil', N'nabil.zahidi@etu.univ-demo.ma', 5),
    (22, N'Zouhair', N'Oumaima', N'oumaima.zouhair@etu.univ-demo.ma', 5),
    (23, N'Martin', N'Léa', N'lea.martin@etu.univ-demo.ma', 5),
    (24, N'Dubois', N'Hugo', N'hugo.dubois@etu.univ-demo.ma', 5);
SET IDENTITY_INSERT dbo.ETUDIANT OFF;
GO

/* Modules (Id 1 à 12) */
SET IDENTITY_INSERT dbo.MODULE ON;
INSERT INTO dbo.MODULE (IdModule, Intitule, VolumeHoraire, IdEnseignant) VALUES
    (1, N'Algorithmique et structures de données', 42, 1),
    (2, N'Programmation orientée objet en C#', 36, 2),
    (3, N'Bases de données relationnelles', 40, 3),
    (4, N'Développement web ASP.NET MVC', 32, 2),
    (5, N'Réseaux informatiques', 36, 4),
    (6, N'Systèmes d''exploitation', 38, 5),
    (7, N'Génie logiciel et UML', 30, 6),
    (8, N'Cryptographie appliquée', 28, 7),
    (9, N'Apprentissage automatique', 34, 8),
    (10, N'Statistiques pour la data', 30, 8),
    (11, N'Sécurité des applications web', 24, 7),
    (12, N'Anglais technique', 20, 6);
SET IDENTITY_INSERT dbo.MODULE OFF;
GO

/* Inscriptions : 132 lignes, aucune en doublon (étudiant, module, année) */
INSERT INTO dbo.INSCRIPTION (IdEtudiant, IdModule, AnneeUniversitaire) VALUES
    (1, 2, N'2025-2026'),
    (1, 6, N'2025-2026'),
    (1, 9, N'2025-2026'),
    (1, 2, N'2026-2027'),
    (1, 4, N'2026-2027'),
    (1, 9, N'2026-2027'),
    (1, 11, N'2026-2027'),
    (2, 7, N'2026-2027'),
    (2, 9, N'2026-2027'),
    (2, 10, N'2026-2027'),
    (2, 12, N'2026-2027'),
    (3, 8, N'2025-2026'),
    (3, 9, N'2025-2026'),
    (3, 10, N'2025-2026'),
    (3, 1, N'2026-2027'),
    (3, 4, N'2026-2027'),
    (3, 8, N'2026-2027'),
    (3, 10, N'2026-2027'),
    (4, 2, N'2026-2027'),
    (4, 5, N'2026-2027'),
    (4, 10, N'2026-2027'),
    (4, 11, N'2026-2027'),
    (5, 1, N'2025-2026'),
    (5, 2, N'2025-2026'),
    (5, 8, N'2025-2026'),
    (5, 4, N'2026-2027'),
    (5, 6, N'2026-2027'),
    (5, 8, N'2026-2027'),
    (5, 11, N'2026-2027'),
    (6, 5, N'2026-2027'),
    (6, 6, N'2026-2027'),
    (6, 7, N'2026-2027'),
    (6, 10, N'2026-2027'),
    (7, 2, N'2025-2026'),
    (7, 7, N'2025-2026'),
    (7, 9, N'2025-2026'),
    (7, 2, N'2026-2027'),
    (7, 6, N'2026-2027'),
    (7, 9, N'2026-2027'),
    (7, 12, N'2026-2027'),
    (8, 5, N'2026-2027'),
    (8, 8, N'2026-2027'),
    (8, 9, N'2026-2027'),
    (8, 11, N'2026-2027'),
    (9, 3, N'2025-2026'),
    (9, 10, N'2025-2026'),
    (9, 11, N'2025-2026'),
    (9, 1, N'2026-2027'),
    (9, 5, N'2026-2027'),
    (9, 6, N'2026-2027'),
    (9, 10, N'2026-2027'),
    (10, 2, N'2026-2027'),
    (10, 7, N'2026-2027'),
    (10, 8, N'2026-2027'),
    (10, 11, N'2026-2027'),
    (11, 8, N'2025-2026'),
    (11, 9, N'2025-2026'),
    (11, 10, N'2025-2026'),
    (11, 2, N'2026-2027'),
    (11, 7, N'2026-2027'),
    (11, 8, N'2026-2027'),
    (11, 9, N'2026-2027'),
    (12, 5, N'2026-2027'),
    (12, 7, N'2026-2027'),
    (12, 9, N'2026-2027'),
    (12, 12, N'2026-2027'),
    (13, 8, N'2025-2026'),
    (13, 9, N'2025-2026'),
    (13, 10, N'2025-2026'),
    (13, 1, N'2026-2027'),
    (13, 4, N'2026-2027'),
    (13, 9, N'2026-2027'),
    (13, 10, N'2026-2027'),
    (14, 1, N'2026-2027'),
    (14, 2, N'2026-2027'),
    (14, 3, N'2026-2027'),
    (14, 9, N'2026-2027'),
    (15, 7, N'2025-2026'),
    (15, 10, N'2025-2026'),
    (15, 12, N'2025-2026'),
    (15, 3, N'2026-2027'),
    (15, 4, N'2026-2027'),
    (15, 8, N'2026-2027'),
    (15, 12, N'2026-2027'),
    (16, 2, N'2026-2027'),
    (16, 8, N'2026-2027'),
    (16, 10, N'2026-2027'),
    (16, 11, N'2026-2027'),
    (17, 5, N'2025-2026'),
    (17, 9, N'2025-2026'),
    (17, 12, N'2025-2026'),
    (17, 5, N'2026-2027'),
    (17, 7, N'2026-2027'),
    (17, 9, N'2026-2027'),
    (17, 12, N'2026-2027'),
    (18, 7, N'2026-2027'),
    (18, 8, N'2026-2027'),
    (18, 9, N'2026-2027'),
    (18, 11, N'2026-2027'),
    (19, 4, N'2025-2026'),
    (19, 5, N'2025-2026'),
    (19, 7, N'2025-2026'),
    (19, 1, N'2026-2027'),
    (19, 3, N'2026-2027'),
    (19, 5, N'2026-2027'),
    (19, 11, N'2026-2027'),
    (20, 8, N'2026-2027'),
    (20, 9, N'2026-2027'),
    (20, 10, N'2026-2027'),
    (20, 11, N'2026-2027'),
    (21, 4, N'2025-2026'),
    (21, 6, N'2025-2026'),
    (21, 8, N'2025-2026'),
    (21, 5, N'2026-2027'),
    (21, 8, N'2026-2027'),
    (21, 9, N'2026-2027'),
    (21, 11, N'2026-2027'),
    (22, 1, N'2026-2027'),
    (22, 7, N'2026-2027'),
    (22, 8, N'2026-2027'),
    (22, 9, N'2026-2027'),
    (23, 5, N'2025-2026'),
    (23, 6, N'2025-2026'),
    (23, 8, N'2025-2026'),
    (23, 2, N'2026-2027'),
    (23, 5, N'2026-2027'),
    (23, 8, N'2026-2027'),
    (23, 9, N'2026-2027'),
    (24, 3, N'2026-2027'),
    (24, 7, N'2026-2027'),
    (24, 8, N'2026-2027'),
    (24, 12, N'2026-2027');
GO

PRINT N'Données de démonstration insérées.';
SELECT (SELECT COUNT(*) FROM dbo.FILIERE)     AS Filieres,
       (SELECT COUNT(*) FROM dbo.ETUDIANT)    AS Etudiants,
       (SELECT COUNT(*) FROM dbo.ENSEIGNANT)  AS Enseignants,
       (SELECT COUNT(*) FROM dbo.MODULE)      AS Modules,
       (SELECT COUNT(*) FROM dbo.INSCRIPTION) AS Inscriptions;
GO
