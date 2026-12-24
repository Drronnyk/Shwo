# Règles pour Claude sur Shwo

Shwo est un projet d'apprentissage. Claude écrit le code, Ronny relit et fusionne.

- Travaille toujours sur une branche préfixée (`feat/`, `fix/`, `test/`, `refactor/`, `docs/`, `ci/`, `chore/`), jamais directement sur `main`.
- Une branche et une pull request par journée du plan ou par sujet.
- Ne fusionne jamais une pull request : c'est Ronny qui valide et fusionne, en *Squash and merge*.
- Travaille en TDD : test qui échoue, code minimal, refactor. `dotnet build` et `dotnet test` doivent passer avant chaque push.
- Respecte la Clean Architecture : le Domain ne dépend de rien, l'Application ne dépend que du Domain.
- Commits au format Conventional Commits (`feat(domain): ...`).
- Chaque description de PR liste les fichiers modifiés, explique le pourquoi de chaque choix et se termine par des questions de relecture pour Ronny.
- N'écris à l'écran que les messages essentiels : pas de texte d'aide qui explique une évidence (voir « Les textes à l'écran » dans `docs/charte-graphique.md`).
- Réponds et écris en français.
