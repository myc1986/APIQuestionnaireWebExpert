# Architecture — bibliothèque de domaine
Port de stockage IQuestionRepository; Question immuable, transition d'état et clé canonique. Aucune dépendance I/O. Les adaptateurs appartiennent au serveur.

```mermaid
classDiagram
class Question {
+Guid Id
+string Text
+string Answer
+Create(text)
+WithAnswer(answer)
}
class IQuestionRepository {
+TryAdd(question)
+Find(id)
+List(offset,limit)
+TryAnswer(id,answer)
}
IQuestionRepository ..> Question
```
Les invariants sont provisoires. ADR à valider sur cardinalité et migration. Pas de service externe directement.
