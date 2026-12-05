# Renommer un dépôt GitHub

Petit outil Windows avec interface graphique pour **renommer ses dépôts GitHub** rapidement, sans passer par le site ni le terminal.

## Fonctionnalités

- Liste tous les dépôts du compte GitHub connecté (publics et privés)
- Sélection au clavier (flèches ↑/↓) ou à la souris
- Champ « Nouveau nom » prérempli avec le nom actuel
- Renommage en un clic (via GitHub CLI)
- Met à jour automatiquement le remote `origin` des copies locales trouvées
  (Documents, Bureau, Téléchargements, `source\repos`)
- Propose de renommer aussi le dossier local

## Prérequis

- Windows (Windows 7 ou plus récent)
- [GitHub CLI (`gh`)](https://cli.github.com/) installé et accessible dans le `PATH`
- Être connecté au compte voulu :

```powershell
gh auth login
```

L'application utilise la session `gh` de la machine : sur un autre PC, elle affichera
les dépôts du compte connecté sur **ce** PC.

## Utilisation

1. Lance `RenommerDepot.exe`
2. Choisis un dépôt dans la liste (flèches ↑/↓)
3. Modifie le nom dans « Nouveau nom »
4. Clique sur **Renommer** (ou double-clic sur le dépôt)

L'ancienne URL GitHub continue de rediriger vers la nouvelle.

## Compilation

Le source est un fichier C# unique, compilable avec le compilateur .NET Framework
intégré à Windows :

```powershell
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:winexe /utf8output `
  /win32icon:github.ico "/resource:github.ico,GitHubIcon.ico" `
  /out:RenommerDepot.exe `
  /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll `
  RenommerDepot.cs
```

## Fichiers

| Fichier | Description |
| --- | --- |
| `RenommerDepot.exe` | Application Windows |
| `RenommerDepot.cs` | Code source C# |
| `github.ico` | Icône de l'application |
| `github.png` | Image d'origine (512×512) |
