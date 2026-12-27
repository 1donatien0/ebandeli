# Journal des versions

Les changements importants de chaque version d'Ebandeli sont notés ici, de la plus récente à la plus ancienne. Les numéros suivent le [versionnage sémantique](https://semver.org/lang/fr/).

## 1.2.0 (26 décembre 2026)

### Ajouté

- **Paquet pour le Microsoft Store**. Cette version demande l'accord de l'utilisateur avant d'intercepter la touche Windows.
- **Politique de confidentialité**.

## 1.1.0 (26 décembre 2026)

### Ajouté

- **Veille prolongée** dans le menu d'alimentation, affichée seulement si le PC la prend en charge et si elle est activée dans Windows.

### Corrigé

- Après un refus de l'autorisation d'administrateur, le menu reste ouvert et le message « Ouverture annulée. » se voit.

## 1.0.0 (24 décembre 2026)

Première version publique d'Ebandeli.

### Ajouté

- **Pastille flottante** Banda : toujours visible, déplaçable, sans prendre le clavier à la fenêtre active ; sa position est retenue.
- **Menu principal** : programmes épinglés, programmes récents et suggestions à gauche ; dossiers de l'utilisateur, nom et photo du compte à droite ; « Tous les programmes » avec retour.
- **Programmes** du menu Démarrer de Windows et **applications du Microsoft Store**, avec leurs icônes.
- **Épingles** par un bouton ou par le clic droit ; les 8 derniers programmes utilisés sont retenus.
- **Clic droit** sur un programme : ouvrir l'emplacement, exécuter en tant qu'administrateur.
- **Recherche** de programmes, de dossiers et de fichiers (Bureau, Documents, Téléchargements), sans tenir compte des accents ni des majuscules ; un texte inconnu peut être exécuté comme une commande.
- **Touche Windows** : tapée seule, elle ouvre Ebandeli ; les combinaisons gardent leur effet ; l'interception se désactive dans les réglages, et le vrai menu Démarrer reste accessible.
- **Navigation au clavier** : flèches, Début, Fin, Entrée, Retour arrière et Échap.
- **Commandes d'alimentation** : veille, arrêt, redémarrage, verrouillage, fermeture de session et changement d'utilisateur.
- **Icône de notification** : ouvrir Ebandeli, régler la touche Windows et le lancement avec Windows, actualiser les programmes, quitter.
- **Instance unique** : un second lancement ouvre le menu de la copie déjà ouverte.
- **Lancement avec Windows**, désactivé par défaut.
- **Réglages** enregistrés dans `%APPDATA%\ebandeli` ; un fichier illisible est mis de côté et un fichier occupé n'est jamais écrasé.
- **Programme d'installation** en français, sans droits d'administrateur, .NET inclus ; la désinstallation ferme Ebandeli et retire le raccourci de démarrage.

### Limites connues

- Le programme n'est pas signé : Windows peut afficher un avertissement SmartScreen.
- Les applications du Microsoft Store et quelques emplacements (Ordinateur, Réseau, Panneau de configuration) gardent une initiale à la place de leur icône.
- Sous le débogueur de Visual Studio, la touche Windows n'est pas interceptée.
