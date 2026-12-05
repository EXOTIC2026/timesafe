# Protocole de test — à exécuter dans une machine virtuelle Windows 11 x64 jetable

Ne JAMAIS tester sur votre ordinateur réel. Prendre un instantané de la VM avant chaque étape.

0. Préparation : VM avec disque système virtuel (60 Go, GPT/UEFI) + second disque virtuel dédié à la sauvegarde **attaché en USB** (sinon TimeSafe ne le détecte pas). Installer Veeam Agent Free (téléchargement unique) dans la VM.
1. Compilation : lancer le workflow `build-windows` (GitHub Actions) ou `dotnet publish` sous Windows. Vérifier : tests du noyau 38/38.
2. Installation : exécuter `TimeSafe-Setup.exe` dans la VM. Attendu : aucune fenêtre PowerShell, raccourci créé, fenêtre TimeSafe s'ouvre. **Si l'interface ne s'ouvre pas : arrêt, ne pas utiliser.**
3. Vérification visuelle : trois boutons, textes en français, cartes dernière/prochaine sauvegarde/place disponible.
4. Dans Veeam : créer le job « ordinateur entier » vers le disque USB virtuel.
5. TimeSafe : « Choisir mon disque » → refuser le disque C: (attendu : absent de la liste / refus).
6. « Sauvegarder maintenant » : noter si l'appel attend la fin, le code de sortie, la durée, l'historique.
7. Activer la sauvegarde automatique : vérifier la tâche `TimeSafeMensuelle` (Planificateur de tâches), déclencher manuellement.
8. Créer la clé de secours (outil Veeam) sur un second disque USB virtuel.
9. Restauration : créer une VM **vierge** avec disque vide, démarrer sur la clé de secours, restaurer l'image, vérifier que Windows démarre et que les fichiers sont présents.
10. Désinstaller TimeSafe : vérifier que les sauvegardes sur le disque externe sont intactes.
Consigner chaque résultat (réussi / échec / observation) dans `docs/VALIDATION.md` avant toute utilisation réelle.
