<p align="center"><img src="docs/header-fr.svg" width="960" alt="Better Audio · Mélangeur de volume pour Windows"></p>

<p align="center"><a href="README.md" lang="en">English</a> · <b>Français</b></p>

<p align="center"><strong>Un seul mélangeur Windows pour le jeu, les appels et la musique.</strong></p>

<p align="center"><a href="https://github.com/smehk/BetterAudio/releases/latest/download/BetterAudioDesktop-win-Setup.exe"><img src="docs/install-fr.svg" width="300" alt="Installer Better Audio sous Windows"></a></p>

<table>
<tr>
<td width="33%" align="center" valign="top">
<img src="docs/route.svg" width="100%" alt="Change de sortie"><br>
<strong>Change de sortie</strong><br>
<sub>Glisse une appli du casque vers les enceintes.</sub>
</td>
<td width="33%" align="center" valign="top">
<img src="docs/pin.svg" width="100%" alt="Garde tes favoris en haut"><br>
<strong>Garde tes favoris en haut</strong><br>
<sub>Épingle ton jeu et masque les applis inutiles.</sub>
</td>
<td width="33%" align="center" valign="top">
<img src="docs/level.svg" width="100%" alt="Règle au pourcent près"><br>
<strong>Règle au pourcent près</strong><br>
<sub>Clique sur la poignée et saisis le volume.</sub>
</td>
</tr>
</table>

## Le même mixage, deux styles

Casque à gauche, enceintes à droite. Ces illustrations montrent les mêmes volumes dans deux styles différents.

<table>
<tr>
<td width="50%" align="center" valign="top">
<img src="docs/line-fr.svg" width="100%" alt="Ligne · Glacier"><br>
<strong>Ligne · Glacier</strong><br>
<sub>Une piste fine avec le volume sur le curseur.</sub>
</td>
<td width="50%" align="center" valign="top">
<img src="docs/studio-fr.svg" width="100%" alt="Studio · Iris"><br>
<strong>Studio · Iris</strong><br>
<sub>Une piste segmentée et des chiffres à largeur fixe.</sub>
</td>
</tr>
</table>

<details>
<summary>Comparer quatre formes de poignée</summary>

Dans **Apparence → Curseur et pourcentage**, compare les quatre styles de piste, les cinq palettes et les formes de poignée. Le curseur de démonstration permet de tester le résultat sans changer le son.

<p align="center"><img src="docs/settings-fr.svg" width="820" alt="Cercle, Trait, Barre, Capsule"></p>

</details>

## Configurer deux sorties

1. Installe Better Audio. Dans le menu de son icône de notification, ouvre **Paramètres → Périphériques**.
2. Choisis deux sorties, renomme-les et règle leur ordre. Par exemple, place le casque à gauche et les enceintes à droite.
3. Lance une lecture audio, ouvre le mélangeur et glisse le nom de l’application dans l’autre colonne. Certaines applications demandent de relancer la lecture pour changer de sortie.

## Infos pratiques

<p align="center">Windows 10 / 11 · Interface en français · Environnement .NET inclus<br>
<a href="https://github.com/smehk/BetterAudio/releases">Notes de version</a> · <a href="https://github.com/smehk/BetterAudio/issues">Signaler un problème</a></p>

<details>
<summary>Gestes et raccourcis</summary>

| Pour | Geste |
| --- | --- |
| Ouvrir le mélangeur | Clic droit sur la flèche des icônes cachées si le raccourci est activé |
| Couper le son | Clic sur l’icône de l’application |
| Ajuster le volume point par point | Ctrl + molette |
| Saisir une valeur | Clic sur la poignée, puis saisie et Entrée |
| Régler à 100 % | Double-clic sur le curseur |
| Organiser la liste | Glisser pour réordonner, clic droit pour épingler ou masquer |

</details>

<details>
<summary>Mises à jour automatiques</summary>

Better Audio vérifie les versions stables sur GitHub après le démarrage puis toutes les six heures. L’application télécharge les mises à jour en arrière-plan et les installe quand tu la quittes. Dans **Général → Mises à jour**, tu peux lancer une vérification, redémarrer quand la version est prête ou désactiver la recherche automatique. Fermer les paramètres laisse le mélangeur actif.

</details>

<details><summary>Compiler et publier</summary>

Sous Windows avec le SDK .NET 8, lance `dotnet build MixerCore.csproj -c Debug -p:Platform=x86` pour le développement. Les mises à jour nécessitent la version installée.

Pour publier depuis main, ouvre **Actions → Windows release → Run workflow** et indique une version inédite comme `v3.6.1`. Le workflow compile le commit choisi, crée la version stable et publie l’installateur, le paquet complet et le fichier de mise à jour. L’envoi d’un nouveau tag de version lance aussi le workflow. Conserve les trois fichiers ensemble.

</details>

Better Audio par [smehk](https://github.com/smehk) · [Licence et exclusions](LICENSE)

Basé sur [EarTrumpet](https://github.com/File-New-Project/EarTrumpet). Voir les [mentions des tiers](THIRD_PARTY_NOTICES.md).
