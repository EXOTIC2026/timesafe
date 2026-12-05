# TimeSafe V2 — État réel de validation (5 décembre 2026)

**Aucun EXE n'est livré.** Cet environnement (Linux, sans Windows, sans accès à NuGet) n'a pas pu compiler l'application WPF ni la lancer. Tout ce qui n'est pas marqué « TESTÉ » est **NON VALIDÉ**.

| Exigence | Statut | Preuve / limite |
|---|---|---|
| Logique métier (état de protection, planification, garde-fou, historique, pilotage du moteur) | **TESTÉ (Linux, .NET 10)** | 38 tests réussis, 0 échec (`tests/TimeSafe.Tests`) |
| Application WPF native C# | Écrite, **NON COMPILÉE** | XAML bien formé (XML) ; C# WPF jamais compilé |
| Interface française, 3 boutons, état de protection | Écrite, **NON AFFICHÉE** | Aucune vérification visuelle possible ici |
| Exécutable autonome x64 | Configuré (`SelfContained`, `PublishSingleFile`), **NON PRODUIT** | |
| Installateur EXE (NSIS) | Script **syntaxiquement valide** (makensis, code 0, avec un faux exe) ; **installation NON TESTÉE** | Installateur de test supprimé, non livré |
| Aucun PowerShell dans l'application | **Vérifié par recherche dans `src` et `installer`** | Le workflow CI s'exécute sous PowerShell côté GitHub, pas l'application |
| Aucun formatage / aucune suppression | Aucun appel de suppression de fichier ni de formatage dans `src` (seule suppression : la tâche planifiée `TimeSafeMensuelle` via schtasks) | Revue de code seulement, pas d'audit indépendant |
| Sauvegarde intégrale | Déléguée à Veeam Agent Free. **Le job Veeam n'est PAS créé par TimeSafe** : à configurer à la main (ordinateur entier → disque externe) | Création automatique **impossible avec l'édition Free** : la doc Veeam indique que `Veeam.Agent.Configurator.exe -import` est réservé aux éditions Workstation et Server (https://helpcenter.veeam.com/docs/agentforwindows/configurator/import.md). Création manuelle obligatoire. |
| Sauvegarde immédiate | Appelle `Veeam.EndPoint.Manager.exe /backup` | **NON TESTÉ**. Codes 0 / -1 / 5 tirés d'une doc Veeam archivée (v2.2) ; l'appel bloque-t-il jusqu'à la fin ? **NON VÉRIFIÉ** |
| Sauvegarde mensuelle | XML de tâche généré et validé (12 mois, rattrapage si PC éteint) | Import via `schtasks /XML` **NON TESTÉ** |
| Détection du disque externe | WMI (disques USB NTFS) | **NON TESTÉ** ; un disque virtuel non-USB ne sera pas détecté |
| Historique | **TESTÉ** (noyau) | Historique propre à TimeSafe, pas celui de Veeam |
| Incrémentales | Dépend de Veeam | **NON VÉRIFIÉ** pour l'édition Free |
| Vérification d'intégrité | **NON IMPLÉMENTÉE** | |
| Clé USB de secours | **NON IMPLÉMENTÉE** | Existence dans Veeam Free : NON VÉRIFIÉ |
| Restauration intégrale / après remplacement du SSD | **NON IMPLÉMENTÉE** (écran d'explication seulement) | Jamais testée |
| « Remonter dans le temps » | Liste l'historique + explication ; pas de navigation dans les points de restauration | |
| Tests en VM, restauration sur disque vierge | **NON FAITS** | Pas de Windows ici |
| Audit indépendant | **NON FAIT** | Aucune entité disponible ; non simulé |

## Points Veeam à confirmer avant tout usage
1. Le contrat de licence (EULA) autorise-t-il à intégrer Veeam dans un installateur ? Non lu. Par défaut, Veeam s'installe séparément.
2. Édition Free : un seul job vers disque local (doc Veeam), usage personnel.
3. Droits administrateur : le manifeste demande `requireAdministrator` (choix de conception, non vérifié comme nécessaire).
4. L'installateur n'est pas signé (aucun certificat gratuit de confiance) : Windows SmartScreen affichera « éditeur inconnu ».

## Mise à jour : .NET 10
.NET 8 n'est plus supporté depuis le 10 novembre 2026 (source : devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support). Le projet cible maintenant .NET 10 (support jusqu'en novembre 2028). Les 38 tests du noyau ont été relancés sous .NET 10 (SDK 10.0.115) : 38 réussis, 0 échec. Le WPF reste NON COMPILÉ.

## Compilation via GitHub (gratuit : dépôt PUBLIC)
GitHub indique que les exécuteurs standard sont gratuits sur les dépôts publics (docs.github.com, « How use of GitHub Actions is measured »). Que `windows-latest` soit bien un exécuteur « standard » dans ton compte : NON VÉRIFIÉ — contrôle que la page Facturation affiche 0 $ après le premier essai.
