# Gestion des activités pédagogiques d'un département

Mini-projet ASP.NET MVC 5 (.NET Framework 4.8), C#, Entity Framework 6 et SQL Server, avec Bootstrap.
Groupe : Saad Kardad, Mehdi Boutaibi, Aymen El Adraoui.

Cinq tables (FILIERE, ETUDIANT, ENSEIGNANT, MODULE, INSCRIPTION), CRUD complet, recherche, filtres, validations, sept règles de gestion et pages de confirmation avant suppression.

## Démarrage rapide

1. Dans SQL Server (SSMS), exécuter `Database/01_creation_base.sql` puis `Database/02_donnees_demo.sql`.
2. Ouvrir `GestionPedagogique.sln` dans Visual Studio 2019 ou 2022.
3. Restaurer les paquets NuGet (clic droit sur la solution).
4. Vérifier la chaîne de connexion dans `GestionPedagogique/Web.config` (par défaut `(localdb)\MSSQLLocalDB`, base `GestionPedagogique`, authentification Windows, aucun mot de passe stocké).
5. Appuyer sur F5 (ou « Exécuter sans débogage »).

## Fonctionnalités

- **Gestion** : filières, étudiants, enseignants, modules, inscriptions, avec validations et refus de suppression si des données en dépendent.
- **Listes** : recherche, filtres, tri par colonne, pagination, export CSV et Excel (.xlsx).
- **Recherche globale** et palette de commandes (`Ctrl K`).
- **Accueil** : chiffres clés, graphiques avec choix de l'année, statistiques par filière, modules les plus demandés, dernières opérations.
- **Étudiants** : fiche imprimable, charge horaire, historique, modules conseillés, étudiants sans inscription.
- **Inscriptions** : détection des doublons, simulateur « et si ? » avant inscription, alerte « module complet ».
- **Outils** : centre de notifications (cloche), journal des opérations (fichier `App_Data/journal.log`, sans toucher au schéma), rapport statistique imprimable.
- **Confort** : mode sombre, thème « Campus », pages d'erreur 404 et 500 avec journal d'erreurs (`App_Data/erreurs.log`).

## Contenu du dépôt

| Élément | Rôle |
|---|---|
| `GestionPedagogique/` | Le projet ASP.NET MVC 5 (modèles, contrôleurs, services, vues, thème) |
| `Database/` | Script de création de la base et jeu de données de démonstration |
| `Docs/Document de conception.docx` | Entités, relations, règles de gestion, architecture, schémas UML |
| `Docs/Guide d'utilisation.docx` | Installation, lancement, utilisation, dépannage |
| `Docs/Plan de tests et demonstration.docx` | Tests à dérouler, trame de démonstration, questions de compréhension |
| `Docs/Schemas/` | Diagrammes UML : classes, services, séquence « inscrire un étudiant », cas d'utilisation |
| `Docs/Rapports/` | Rapports des séances 1 à 4 |

## Dépannage

- **« Une erreur est survenue » sur toutes les pages** : la base est injoignable. Vérifier que l'instance LocalDB répond et que la base existe avec ses fichiers `.mdf`. Si LocalDB garde une base dont le fichier a disparu (erreur 5120), la supprimer (`DROP DATABASE GestionPedagogique;` depuis `master`) puis rejouer les deux scripts du dossier `Database/`.
- Le détail technique d'une erreur est visible sur la page d'erreur (uniquement sur l'ordinateur local) et dans `App_Data/erreurs.log`.

## Règle de travail

Le recours à l'IA est autorisé dans ce cours, à condition que chaque membre du groupe sache expliquer le code. Le plan de tests contient des questions de compréhension pour s'y préparer.
