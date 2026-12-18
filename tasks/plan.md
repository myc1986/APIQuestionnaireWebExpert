# APIQuestionnaireWebExpert — feuille de route (référence FR)

## Audit et rôle
Base master : deux bibliothèques historiques dupliquées (.NET Framework/Silverlight). Ce dépôt contient le modèle Question/Reponse utilisé par QuestionnaireExpert : il n'est plus considéré comme absent. Les gestionnaires statiques ont un état partagé et des lectures non initialisées; cohérence des clés et des réponses à vérifier. Il devient la source unique des règles métier, sans dépendance de transport ni de base de données.

## Backlog agile
| Lot | Priorité | Livraison et preuve |
|---|---|---|
| D0 | P0 | Valider cardinalité, identifiants historiques, dédoublonnage Unicode, expert humain/moteur d'inférence, règles de confidentialité en atelier co-conception. |
| D1 | P0 | Domaine SDK .NET 11, entrées strictes, état immuable, port repository atomique, tests de régression et CI 3 OS. |
| D2 | P0 | Contrat de stockage avec tests de concurrence, transactions, identité stable; gérer migrations et correspondance des anciennes clés. |
| D3 | P1 | Règles d'inférence si spécifiées, TDD et tests de propriétés; localiser messages via les couches de présentation. |
| D4 | P1 | Package versionné, SBOM, signature, tests de compatibilité et rapport de couverture. |

PDCA : reproduction minimale -> test qui échoue -> correctif -> test vert et analyse -> documentation et prévention. Revue, sprint de deux semaines proposé, démo et rétro. Sécurité : ASVS/MASVS et NIST SSDF selon applicabilité, menace STRIDE et preuves contrôlées; aucune certification déclarée.

## Décisions provisoires
Le premier squelette moderne accepte une réponse par question, texte Unicode normalisé, identifiant opaque GUID. À valider contre les données historiques avant migration. Les solutions historiques sont conservées et ne sont pas construites par la nouvelle CI. Aucun stockage de production ici.

## Actualisation métier validée par le propriétaire
Réponse humaine si aucune réponse vérifiée ne correspond dans l'historique du système; réutilisation uniquement du texte vérifié. Une proposition humaine n'est pas encore une réponse publique. États PendingHuman, PendingVerification, Verified; rejet revient à PendingHuman, révision empêche une validation obsolète. La recherche initiale est exacte sur clé canonique: aucun texte généré ni extrapolation. Un moteur IA sémantique devra proposer des correspondances à partir d'une source autorisée et vérifiée; sinon abstention et file humaine. Persistance partagée et migration avec validation explicite des anciens avis à réaliser. Authentification et séparation effective des rôles non démontrées en prototype.
