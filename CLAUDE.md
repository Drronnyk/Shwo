# Règles pour Claude sur Shwo

Shwo est un projet d'apprentissage. Claude écrit le code, Ronny relit et fusionne.

- Travaille toujours sur une branche préfixée (`feat/`, `fix/`, `test/`, `refactor/`, `docs/`, `ci/`, `chore/`), jamais directement sur `main`.
- Une branche et une pull request par journée du plan ou par sujet.
- Ne fusionne jamais une pull request : c'est Ronny qui valide et fusionne, en *Squash and merge*.
- Travaille en TDD : test qui échoue, code minimal, refactor. `dotnet build` et `dotnet test` doivent passer avant chaque push.
- Respecte la Clean Architecture : le Domain ne dépend de rien, l'Application ne dépend que du Domain.
- Commits au format Conventional Commits (`feat(domain): ...`).
- Chaque description de PR liste les fichiers modifiés, explique le pourquoi de chaque choix et se termine par des questions de relecture pour Ronny.
- Réponds et écris en français.
