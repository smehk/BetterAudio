<p align="center"><img src="docs/header-fr.svg" width="960" alt="Better Audio · Mélangeur de volume pour Windows"></p>

<p align="center"><a href="README.md" lang="en">English</a> · <b>Français</b></p>

<p align="center"><strong>Garde le jeu dans ton casque et envoie la musique sur tes enceintes.</strong><br>
Glisse une application d’une sortie à l’autre sans ouvrir les paramètres de Windows.</p>

<p align="center"><a href="https://github.com/smehk/BetterAudio/releases/latest/download/BetterAudioDesktop-win-Setup.exe"><img src="docs/install-fr.svg" width="300" alt="Installer Better Audio sous Windows"></a></p>

<p align="center">Windows 10 / 11 · Interface en français · Environnement .NET inclus<br>
<a href="https://github.com/smehk/BetterAudio/releases">Notes de version</a> · <a href="https://github.com/smehk/BetterAudio/issues">Signaler un problème</a></p>

## Configurer deux sorties

1. Installe Better Audio. Dans le menu de son icône de notification, ouvre **Paramètres → Périphériques**.
2. Choisis deux sorties, renomme-les et règle leur ordre. Avec VoiceMeeter, tu peux placer **Input** à côté de **AUX Input**.
3. Lance une lecture audio, ouvre le mélangeur et glisse le nom de l’application dans l’autre colonne. Certaines applications demandent de relancer la lecture pour changer de sortie.

| Pour | Geste |
| --- | --- |
| Ouvrir le mélangeur | Clic droit sur la flèche des icônes cachées si le raccourci est activé |
| Couper le son | Clic sur l’icône de l’application |
| Ajuster le volume point par point | Ctrl + molette |
| Saisir une valeur | Clic sur la poignée, puis saisie et Entrée |
| Régler à 100 % | Double-clic sur le curseur |
| Organiser la liste | Glisser pour réordonner, clic droit pour épingler ou masquer |

## Personnaliser les curseurs

Dans **Apparence → Curseur et pourcentage**, compare les quatre styles de piste, les cinq palettes et les formes de poignée. Le curseur de démonstration permet de tester le résultat sans changer le son.

<p align="center"><img src="docs/settings.png" width="820" alt="Aperçu en direct avec poignée ronde, pourcentages centrés et palette Sauge"></p>

## Mises à jour

Better Audio vérifie les versions stables sur GitHub après le démarrage puis toutes les six heures. L’application télécharge les mises à jour en arrière-plan et les installe quand tu la quittes. Dans **Général → Mises à jour**, tu peux lancer une vérification, redémarrer quand la version est prête ou désactiver la recherche automatique. Fermer les paramètres laisse le mélangeur actif.

<details><summary>Compiler et publier</summary>

Sous Windows avec le SDK .NET 8, lance `dotnet build MixerCore.csproj -c Debug -p:Platform=x86` pour le développement. Les mises à jour nécessitent la version installée.

Pour publier depuis main, ouvre **Actions → Windows release → Run workflow** et indique une version inédite comme `v3.6.1`. Le workflow compile le commit choisi, crée la version stable et publie l’installateur, le paquet complet et le fichier de mise à jour. L’envoi d’un nouveau tag de version lance aussi le workflow. Conserve les trois fichiers ensemble.

</details>

Better Audio par [smehk](https://github.com/smehk) · [Licence et exclusions](LICENSE)
