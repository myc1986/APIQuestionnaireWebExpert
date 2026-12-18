# Domaine — réponse humaine et historique vérifié
```mermaid
stateDiagram-v2
 [*] --> PendingHuman: question inconnue
 PendingHuman --> PendingVerification: réponse humaine
 PendingVerification --> Verified: revue humaine de la révision
 PendingVerification --> PendingHuman: rejet
 Verified --> Verified: réutilisation exacte
```
Le domaine ne dépend ni de base de données ni d'IA. HistoryAnswerService expose uniquement VerifiedAnswer et la date de vérification; Candidate reste réservé aux réviseurs. Une révision unique empêche une validation obsolète. La recherche exacte normalisée ne suppose jamais que des paraphrases sont équivalentes. Le système s'abstient lorsque la réponse manque; la future recherche sémantique doit pointer uniquement vers des sources vérifiées et ne doit pas produire de texte sans preuve.
