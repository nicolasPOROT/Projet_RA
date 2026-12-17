# Projet RA - Duel Pokémon

Jeu de réalité augmentée réalisé avec Unity et Vuforia. Les joueurs manipulent des cartes Pokémon devant la caméra pour déclencher des interactions.

## Lancer le projet

1. Installez **Unity 6.3 (6000.3.15f1)** depuis Unity Hub. 
Pour générer un APK, ajoutez **Android Build Support**, **Android SDK & NDK Tools** et **OpenJDK**.
2. Clonez le dépôt et récupérez les fichiers gérés par Git LFS.

   ```bash
   git lfs install
   git clone https://github.com/nicolasPOROT/Projet_RA.git
   cd Projet_RA
   git lfs pull
   ```

3. Placez `com.ptc.vuforia.engine-11.4.4.tgz` dans le dossier `Packages/`. Le manifeste Unity attend cette archive locale. Si vous avez téléchargé l’installateur `.unitypackage`, importez-le dans Unity via **Assets > Import Package > Custom Package** pour installer Vuforia. [Télécharger Vuforia Engine](https://developer.vuforia.com/downloads/sdk) · [Guide d’installation Vuforia pour Unity](https://developer.vuforia.com/library/vuforia-engine/unity-extension/vuforia-engine-package-unity/)
4. Ajoutez le dossier `Projet_RA` dans Unity Hub, ouvrez le projet et chargez [PlayScene](Assets/Scenes/PlayScene.unity). Si Vuforia demande une clé, renseignez votre clé dans **Window > Vuforia Engine > Configuration**.
5. Pour tester dans l’éditeur, utilisez une webcam, appuyez sur **Play** et présentez les cartes à la caméra.

### Générer et lancer l’APK Android

1. Dans Unity, ouvrez **File > Build Profiles**, sélectionnez **Android** et activez ce profil.
2. Vérifiez que `Assets/Scenes/PlayScene.unity` figure dans la liste des scènes incluses. Laissez **Build App Bundle** décoché, puis cliquez sur **Build** pour générer un fichier `.apk`.
3. Installez l’APK sur un téléphone **Android 10 ou ultérieur (ARM64)**, ouvrez l’application et autorisez l’accès à la caméra. Vous pouvez aussi utiliser **Build And Run** avec un téléphone connecté en USB et le débogage USB activé.

## Marqueurs à imprimer

Les six images sont dans [Assets/RA-image](Assets/RA-image/). Pour respecter l’échelle utilisée par le jeu, imprimez chaque image à **8 cm de large**, en conservant ses proportions et son image entière. Gardez les cartes bien éclairées et évitez les reflets.

| Carte | Image à imprimer | Rôle |
| --- | --- | --- |
| A · Pikachu | [pikachu.jpg](Assets/RA-image/pikachu.jpg) | Premier Pokémon et repère de la zone de dépôt |
| B · Brutalibré | [brutalibre.jpg](Assets/RA-image/brutalibre.jpg) | Second Pokémon |
| C · Arène | [arene.jpg](Assets/RA-image/arene.jpg) | Fait apparaître l’arène et permet de récupérer l’énergie |
| D · Énergie | [energy.jpg](Assets/RA-image/energy.jpg) | Récupère et transporte l’énergie |
| E · Absol | [absol.jpg](Assets/RA-image/absol.jpg) | Troisième Pokémon et déclenche la célébration du niveau 3 |
| Pokédex | [pokedex.jpg](Assets/RA-image/pokedex.jpg) | Affiche la fiche du Pokémon détecté le plus proche |

## Comment jouer

1. **Duel :** Présentez A et B et orientez le haut de chaque carte vers l’autre. Laissez les Pokémon se saluer, puis rapprochez les cartes en les gardant face à face pour déclencher le combat. Si le jeu vous le demande, écartez-les d’abord un peu.
2. **Énergie :** Placez C entre A et B, puis approchez D de C pour récupérer l’énergie. Vous avez **30 secondes** pour poser D sur la cible près de Pikachu. Le chrono se met en pause si la caméra perd Pikachu ou la carte Énergie, et s’arrête au dépôt. En cas d’expiration, utilisez *Réessayer le transport*.
3. **Victoire :** Après le dépôt, présentez E. Absol danse, puis la musique de victoire et les confettis se déclenchent. Le bilan affiche le score et le temps total. Le bouton *Recommencer* relance la partie.

Vous pouvez présenter le **Pokédex** à tout moment. La fiche de Pikachu, Brutalibré ou Absol apparaît en réalité augmentée sur la carte Pokédex selon le Pokémon détecté le plus proche.
