# Ebandeli

Lanceur personnel pour Windows. Une pastille flottante, Banda, ouvre un menu qui réunit les programmes, les dossiers, la recherche et les commandes d'alimentation.

Les noms viennent du lingala : **Ebandeli** signifie « commencement », et **Banda** « commence ».

<p align="center">
  <img src="docs/captures/menu.png" alt="Le menu d'Ebandeli, ouvert au-dessus de la pastille" width="400">
  <img src="docs/captures/recherche.png" alt="La recherche d'Ebandeli : programmes, applications et fichiers" width="400">
</p>

## Fonctionnalités

- **Pastille flottante** : toujours visible, déplaçable ; sa position est retenue d'un lancement à l'autre.
- **Programmes** : ceux du menu Démarrer de Windows et les applications du Microsoft Store, avec les programmes épinglés et les derniers utilisés.
- **Recherche** : programmes, dossiers et fichiers du Bureau, des Documents et des Téléchargements, sans tenir compte des accents ni des majuscules. Un texte inconnu peut être exécuté comme une commande.
- **Touche Windows** : tapée seule, elle ouvre Ebandeli. Les combinaisons comme Windows + E gardent leur effet, et l'interception se désactive dans les réglages.
- **Alimentation** : veille, veille prolongée si Windows la permet, arrêt, redémarrage, verrouillage, fermeture de session et changement d'utilisateur.
- **Icône de notification** : ouvrir Ebandeli, régler la touche Windows et le lancement avec Windows, actualiser les programmes, quitter.
- **Une seule copie** : un second lancement ouvre le menu de la copie déjà ouverte.

## Installation

Ebandeli demande Windows 10 ou 11, en 64 bits. Il est gratuit, et .NET est déjà inclus. Choisir une seule des deux façons de l'installer.

### Depuis le Microsoft Store

Ouvrir [Ebandeli dans le Microsoft Store](https://apps.microsoft.com/detail/9NHPDNGLTQN0), puis l'installer. Cette version est signée par Microsoft, et le Store la met à jour. Au premier lancement, elle demande si la touche Windows doit ouvrir Ebandeli.

### Depuis GitHub

1. Télécharger `ebandeli-setup.exe` depuis la [dernière version publiée](../../releases/latest).
2. Lancer le programme d'installation. Il ne demande pas de droits d'administrateur.

Ebandeli s'installe dans `%LOCALAPPDATA%\Programs\Ebandeli`. Il se désinstalle depuis « Programmes installés » de Windows ; s'il est ouvert, il est d'abord fermé.

Ce programme d'installation n'est pas signé : Windows peut afficher un avertissement SmartScreen au premier lancement.

## Utilisation

- **Clic** sur la pastille : ouvrir ou fermer le menu. **Glisser** : la déplacer. **Clic droit** : « Quitter Ebandeli ».
- **Clic droit** sur un programme : l'ouvrir, l'épingler ou le retirer, ouvrir son emplacement, l'exécuter en tant qu'administrateur.
- **Bouton « ⋯ »** en haut du menu : réglages, menu Démarrer de Windows, actualisation des programmes, « Quitter Ebandeli ».

### Raccourcis clavier

| Touche | Effet |
|---|---|
| Windows | Ouvrir ou fermer Ebandeli |
| Haut, Bas | Se déplacer dans la liste |
| Début, Fin | Aller au premier ou au dernier élément |
| Droite, Gauche | Passer des programmes aux dossiers, et inversement |
| Entrée | Ouvrir l'élément choisi |
| Retour arrière | Revenir au dossier précédent |
| Échap | Fermer un menu, effacer la recherche, revenir en arrière ou fermer Ebandeli |

## Données enregistrées

Les réglages (`settings.json`) et le journal (`ebandeli.log`) se trouvent dans `%APPDATA%\ebandeli`. Ils sont conservés à la désinstallation. Ebandeli n'envoie aucune donnée sur Internet : voir la [politique de confidentialité](docs/confidentialite.md).

## Développement

Ebandeli est écrit en C# avec WPF et .NET 10.

### Prérequis

- SDK .NET 10, version x64 (y compris sur un PC ou une machine virtuelle ARM)
- Visual Studio 2026 avec la charge de travail « Développement .NET Desktop »
- [Inno Setup 6](https://jrsoftware.org/isinfo.php), pour créer l'installateur

### Compiler, lancer et tester

Ouvrir `Ebandeli.sln` dans Visual Studio et appuyer sur F5, ou :

```powershell
dotnet build
dotnet run --project src/Ebandeli
dotnet test
```

Sous le débogueur (F5), la touche Windows n'est pas interceptée : un point d'arrêt figerait le clavier et la souris de Windows. Pour l'essayer, lancer sans débogueur (Ctrl + F5).

La solution se compile aussi sous macOS et Linux, mais l'application et les tests ne s'exécutent que sous Windows. GitHub Actions compile le projet et lance les tests à chaque push.

### Structure

```
src/Ebandeli/
  Models/      Programmes, lignes du menu et réglages
  Services/    Catalogue, recherche, icônes, réglages, lancement, clavier, instance unique
  Views/       Pastille (BandaWindow), menu (LauncherWindow), icône de notification
  Themes/      Couleurs et styles
  Interop/     Appels natifs à Windows
  Helpers/     Journal, texte, écran, placement
tests/         Tests unitaires (xUnit)
installer/     Script Inno Setup, paquet du Microsoft Store et scripts de construction
docs/          Captures d'écran du README
```

### Créer l'installateur

```powershell
powershell -ExecutionPolicy Bypass -File installer\build.ps1
```

Le script publie un seul `ebandeli.exe`, .NET inclus, puis appelle Inno Setup. L'installateur est créé dans `installer/output/`. Le numéro de version se change dans `src/Ebandeli/Ebandeli.csproj` et dans `installer/ebandeli.iss` ; un test vérifie qu'ils restent d'accord.

### Créer le paquet du Microsoft Store

```powershell
powershell -ExecutionPolicy Bypass -File installer\store\build.ps1
```

Le script compile Ebandeli avec `-p:StoreBuild=true`, puis crée `installer/output/ebandeli-store.msix`. Cette version diffère sur deux points : elle demande l'accord de l'utilisateur avant d'intercepter la touche Windows, et elle se lance avec Windows par le mécanisme prévu pour le Store. Le paquet n'est pas signé : Microsoft le signe après l'avoir vérifié.

Les changements de chaque version sont décrits dans le [journal des versions](CHANGELOG.md).

## Auteur

Donatien Byakombe

## Licence

Ebandeli est distribué sous la [licence MIT](LICENSE).
