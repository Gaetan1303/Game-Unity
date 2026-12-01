# SDD --- Software Design Document

## Le Vilain Isekai --- Game-Unity

> Description technique du dépôt tel qu'il a été consulté, complétée par
> le code livré le 27 novembre 2026 (révision 0.2). Ce document décrit
> l'architecture présente ; il ne propose pas une architecture de
> remplacement. Les éléments ajoutés dans la révision 0.2 n'ont pas été
> exécutés dans Unity par l'auteur de la révision.

-   **Dépôt :** `Gaetan1303/Game-Unity`
-   **Branche consultée :** `main` (état du 26 novembre 2026), complétée par les livraisons du 27 novembre 2026
-   **Moteur :** Unity `6000.5.3f1`
-   **Langage :** C#
-   **Rendu :** URP 2D / sprites dans un espace 3D
-   **Entrées :** Unity Input System `1.19.0`
-   **Tests :** Unity Test Framework `1.7.0`
-   **Assemblies :** `Game.Runtime`, `Game.Tests.EditMode`
-   **État de référence :** 27 novembre 2026 --- révision 0.2

------------------------------------------------------------------------

## 1. Objet du document

Le SDD décrit :

-   les dépendances et la configuration Unity ;
-   les dossiers et composants principaux ;
-   les flux de combat et de progression ;
-   le stockage des données et la sauvegarde ;
-   les scènes et outils d'éditeur ;
-   l'animation et le pipeline graphique ;
-   les tests visibles et les limites de l'inspection.

Le code de la branche `main` est la référence pour l'état
d'implémentation. Le README est traité comme une documentation de
présentation qui peut être obsolète.

## 2. Environnement technique

### 2.1 Version Unity

`ProjectSettings/ProjectVersion.txt` :

-   Unity `6000.5.3f1`.

### 2.2 Packages notables

`Packages/manifest.json` déclare notamment :

-   `com.unity.render-pipelines.universal` `17.6.0` ;
-   `com.unity.inputsystem` `1.19.0` ;
-   `com.unity.test-framework` `1.7.0` ;
-   packages Unity 2D Animation, Sprite, Tilemap, Aseprite et PSD Importer ;
-   UGUI et Timeline.

La présence d'un package dans le manifeste ne signifie pas que toutes
ses fonctionnalités sont utilisées dans le gameplay.

### 2.3 Rendu et physique

Le gameplay utilise des `CharacterController`, des `Transform`, des
`Collider` et des `SpriteRenderer`. Les sprites sont affichés dans une
scène spatiale ; la caméra suit le héros et la norme prévoit une
projection orthographique pixel-perfect.

Le projet n'est pas un jeu 2D purement basé sur la physique 2D :
plusieurs interactions de gameplay s'appuient sur les types 3D de Unity
(`Vector3`, `CharacterController`, `Collider`).

## 3. Structure du dépôt

### 3.1 Répertoires principaux

``` text
Assets/
  _Project/
    Editor/                 Outils de génération/import dans Unity Editor
                            (GameSetupMenu, LibraryCatalog, DungeonCatalog,
                            SpriteImporter)
    Resources/
      Animations/           Clips JSON chargés à l'exécution
      ArteDatabase.asset    Bases générées par le menu « Jeu > 1 »
      SkillDatabase.asset
      CharacterDatabase.asset
      ItemDatabase.asset
    ScriptableObjects/
      Artes/ Skills/        Définitions d'artes et de compétences
      Characters/ Items/    Fiches de personnages et objets
      Enemies/ Rooms/       Fiches d'ennemis et modèles de salles
      Dungeons/             Configurations de donjon
      Worlds/               Données de mondes
    Scripts/
      Game.Runtime.asmdef   Assembly des scripts de jeu
      Allies/               IA des alliés et rendu sprite
      Animation/            Modèle, bibliothèque et lecteur d'animation
      Combat/               Dégâts, santé, artes, combos
      Core/                 Entrées, caméra, gestion globale, effets
      Dungeon/              Plan, salles, contrôleur et HUD de donjon,
                            fabrique d'ennemis
      Enemies/              IA et rendu des ennemis
      Library/              Bases d'artes et de compétences, bonus
      Party/                Modèle de groupe, personnages, objets, bases,
                            sauvegarde
      Player/               Contrôle, statistiques, ciblage, artes du héros
      UI/                   HUD, menus, interfaces de Hub, kit d'interface
      World/                Rencontres, résultats, portails, Hub, PNJ
    Scenes/
      TestArena.unity       Scènes TestArena, Hub et Dungeon : créées par
                            les menus d'éditeur
    Tests/
      EditMode/             Game.Tests.EditMode.asmdef et 8 fichiers de tests
AssetPack/
  source_original/          Sources graphiques
  source/                   Sprites normalisés
  comfy_input/              Entrées préparées pour ComfyUI
  comfy_output/             Résultats générés
  unity_ready/               Résultats convertis aux normes du jeu
  comfyui/workflows/         Graphes ComfyUI
  characters/                Paramètres personnage et poses
  pose_guides/               Guides de poses
  tools/                     Scripts Python de pipeline
ProjectSettings/
Packages/
```

Cette arborescence est synthétique : certains fichiers et dossiers sont
omis pour la lisibilité. Les bases `Resources/*Database.asset` et les
dossiers `ScriptableObjects/` sont produits par les outils d'éditeur ;
leur versionnement est une décision ouverte.

### 3.2 Ressources Unity

Les assets de données sont chargés via `Resources.Load` par des bases
telles que `ArteDatabase`, `SkillDatabase`, `CharacterDatabase` et
`ItemDatabase`. Les animations sont chargées depuis
`Resources/Animations`, les sprites depuis `Resources/Sprites`.

Les bases sont générées par le catalogue d'éditeur. Leur absence
éventuelle du dépôt versionné doit être distinguée de l'existence de
leurs classes et de leur mécanisme de génération : sans base, le jeu
reste lançable avec un héros minimal et les artes assignés à la main.

Les données de donjon (`DungeonConfig`, `RoomTemplate`, `EnemyData`) ne
passent pas par `Resources` : une configuration référence directement ses
modèles de salle et ses fiches d'ennemis, et un `WorldData` référence sa
configuration.

### 3.3 Assemblies

`Game.Runtime` (`Scripts/Game.Runtime.asmdef`) contient les scripts de
jeu et référence `Unity.InputSystem`. `Game.Tests.EditMode`
(`Tests/EditMode`) contient les tests, limités à l'éditeur. Les scripts
d'éditeur (`Editor/`) restent dans l'assembly d'éditeur par défaut, qui
référence automatiquement `Game.Runtime`.

## 4. Démarrage et cycle de vie

### 4.1 Bootstrap global

`GameManager.Boot()` est marqué `RuntimeInitializeOnLoadMethod(BeforeSceneLoad)`. Il crée un objet persistant et y ajoute :

-   `GameManager` ;
-   `ComboTracker` ;
-   `BattleManager` ;
-   `PartyManager` ;
-   `GameMenu` ;
-   `HubUI`.

Le groupe global et les gestionnaires de jeu ne dépendent donc pas
uniquement de leur présence dans une scène. `DontDestroyOnLoad`
maintient cet objet au fil des chargements de scènes.

### 4.2 Chargement de partie

`PartyManager.Awake()` :

1.  tente de lire `save.json` depuis `Application.persistentDataPath` ;
2.  désérialise les données avec `JsonUtility` ;
3.  si le fichier manque, est invalide ou ne contient pas de membres
    exploitables, crée une nouvelle partie ;
4.  construit le `PartyModel` avec les bases de personnages, objets et
    compétences ;
5.  restaure la liste des mondes conquis dans `GameManager`.

Un fallback de base de personnages peut créer un personnage héros
minimal si la base de personnages n'est pas disponible.

### 4.3 Changements de scène

`BattleManager` écoute `SceneManager.sceneLoaded` et réinitialise l'état
de combat en `Field` après chargement. Les portails utilisent
`SceneManager.LoadScene` après validation de la destination et de sa
présence dans les scènes disponibles.

`GameManager.CurrentWorld` mémorise le dernier monde choisi par un
portail ; la scène `Dungeon` s'en sert pour savoir quel donjon générer.
`GameManager.Paused` arrête le temps pendant les menus ; les menus
rendent le temps à la fermeture, et les chargements de scène
réinitialisent l'échelle de temps.

## 5. Architecture logique

L'architecture est organisée par domaines fonctionnels, avec un modèle
de groupe séparé de la scène et des composants Unity qui l'exposent au
gameplay.

### 5.1 Couche gameplay / scène

Composants attachés aux acteurs ou objets de scène :

-   `PlayerController`, `PlayerStats`, `ArteCaster`, `TargetSelector` ;
-   `AllyAI`, `EnemyAI` ;
-   `Health`, `Knockable` ;
-   `EncounterZone`, `BattleManager` ;
-   `HeroVisual`, `EnemySprite`, `AllySprite`, `NpcSprite`, `Billboard` ;
-   `Hud`, `GameMenu`, `HubUI`, `HubController`, `HubInteractable` ;
-   `DungeonController`, `DungeonHud`.

### 5.2 Modèle de groupe

`PartyModel` concentre la logique métier de :

-   état des membres ;
-   calcul des statistiques ;
-   équipement ;
-   compétences ;
-   inventaire ;
-   galds ;
-   expérience et niveaux.

Il est construit à partir de `PartyData` et des bases de données
injectées. Les commentaires du code indiquent explicitement que cette
logique est conçue pour ne pas dépendre des scènes Unity et être
testable sans lancer le jeu.

`PartyModel` expose un compteur `Version` incrémenté à chaque
modification et un événement `LevelUp`. `PlayerStats` (héros) et
`AllyAI` (alliés) sont des adaptateurs de scène : ils lisent leur état
dans le modèle, comparent la version à chaque image pour se mettre à
jour (niveau, équipement et compétences changent donc les statistiques en
direct) et se désabonnent de `LevelUp` à leur désactivation.

### 5.3 Données configurables

Les données éditables sont portées par des ScriptableObjects :

-   `ArteData` ;
-   `SkillData` ;
-   `CharacterData` ;
-   `ItemData` ;
-   `EnemyData` ;
-   `RoomTemplate` ;
-   `DungeonConfig` ;
-   `WorldData`.

Les bases (`ArteDatabase`, `SkillDatabase`, `CharacterDatabase`,
`ItemDatabase`) regroupent les assets d'un type et valident leur
cohérence (`Validate`). Les assets de données sont référencés par
identifiants stables lorsque les données sont sauvegardées. Un
ScriptableObject est déclaré seul dans un fichier du même nom : Unity
retrouve ainsi son script.

## 6. Combat

### 6.1 États de combat

`BattleManager` définit trois états :

-   `Field` : exploration / déplacement hors combat ;
-   `Battle` : rencontre active ;
-   `Results` : écran de résultats après victoire.

Flux principal :

``` text
Field
  └─ EncounterZone déclenchée
       └─ Battle
            └─ tous les ennemis de la zone sont morts
                 └─ Win()
                      └─ Results
                           └─ confirmation joueur
                                └─ Field
```

Le flux décrit la victoire. Le game over du héros est géré séparément
par `PlayerController`, qui attend deux secondes (temps réel) puis :

-   si un `DungeonController` est présent, lui demande de prendre en
    charge la mort (`HandlePlayerDeath`) : retour au Hub s'il est
    configuré et chargeable ;
-   sinon recharge la scène active, si celle-ci est présente dans les
    Build Settings.

### 6.2 Rencontres

`EncounterZone` référence un tableau d'`EnemyAI`, un rayon de déclenchement, une bannière et des récompenses. Au déclenchement :

-   les ennemis passent de dormants à actifs ;
-   `BattleManager.Begin()` démarre la rencontre ;
-   la zone vérifie ensuite si tous les ennemis sont morts ;
-   la victoire déclenche les récompenses.

Une zone sans ennemi vivant est ignorée et journalise un avertissement.

Dans un donjon, `DungeonController` fabrique les rencontres à
l'exécution : les ennemis sont créés inactifs par `EnemyFactory`, puis
une `EncounterZone` est créée inactive, renseignée (ennemis,
récompenses, bannière, rayon couvrant la salle) et activée, de sorte
qu'elle se déclenche dès l'entrée. Le contrôleur surveille lui-même la
mort des ennemis de la salle pour déverrouiller les portes.

### 6.3 Contrôle du héros

`GameInput` centralise les lectures clavier, souris et manette, y
compris les entrées de menu, l'interaction et le mode de déplacement.
`PlayerController` :

-   lit les entrées ;
-   gère le verrouillage de cible et le déplacement selon
    `BattleMovement` ;
-   gère la course et le saut ;
-   contrôle la garde ;
-   délègue les artes à `ArteCaster` ;
-   déclenche l'attaque normale ;
-   verrouille ses entrées pendant les résultats, les menus et les
    transitions de salle (`BattleManager.ControlsLocked`) ;
-   reçoit les événements de dégâts pour ouvrir la fenêtre d'annulation.

**Modes de déplacement.** `BattleMovement.Free` (défaut) : vecteur de
déplacement borné à 1, dans le plan de l'écran, avec rotation vers la
cible pendant un combat. `BattleMovement.Linear` : déplacement sur la
ligne héros-cible ; la course libre (Maj) en sort temporairement. La
commande de bascule (F, clic du stick gauche) mémorise le choix dans
`PlayerPrefs` et affiche un message dans le HUD.

**Intention d'arte.** `ArteIntent.Resolve` filtre la direction lue au
moment de l'attaque : en mode libre, une direction maintenue depuis plus
de `FlickWindow` (0,25 s) est traitée comme neutre ; en mode linéaire elle
est conservée. Cette fonction est pure et testée.

Le contrôleur dépend notamment de `CharacterController`, `Health`,
`Knockable`, `TargetSelector`, `PlayerStats` et `ArteCaster` ; ces
dépendances sont déclarées (`RequireComponent`, au plus trois types par
attribut) ou vérifiées au démarrage avec un message d'erreur.

### 6.4 Ciblage

`TargetSelector` collecte les ennemis du registre `EnemyAI.All`, filtre
les ennemis actifs, vivants et dans la portée, puis sélectionne/cycle la
cible. Les alliés peuvent utiliser la cible du héros comme cible
prioritaire.

Le sélecteur réutilise ses tampons (aucune liste allouée par
recherche), retient simplement le plus proche pour l'auto-ciblage et ne
trie que pour le changement de cible. Il met en cache le `Health` de la
cible courante.

### 6.5 Dégâts et santé

`DamageInfo` transporte :

-   quantité de dégâts ;
-   impulsion de recul ;
-   dégâts d'équilibre ;
-   projection verticale ;
-   mise à terre ;
-   indicateur magique (non exploité par `Health` pour l'instant) ;
-   équipe source ;
-   indicateur de coup du héros.

`Health` maintient PV et équilibre, applique les multiplicateurs (dont
`damageMultiplier`, alimenté par la défense), gère garde normale, garde
parfaite, super armure, soins, changement de PV maximum en cours de jeu
(`SetMaxHp`) et mort. L'état de garde et d'armure s'écrit par `SetGuard`
et `GrantArmor`. Un combattant `Dormant` (ennemi dont la rencontre n'a pas
démarré, PNJ) ne peut pas être touché. `Health` expose des événements
(`OnChanged`, `OnDamaged`, `OnStaggered`, `OnDied`, `OnPerfectGuard`) et
un registre statique des composants actifs.

`CombatUtil.Hit` parcourt ce registre pour appliquer une zone
cylindrique 2,5D (rayon horizontal et tolérance verticale) : il n'utilise
ni requête physique ni tampon partagé, il est donc ré-entrant, et il
ignore alliés, morts et dormants. `CombatUtil` expose l'événement
`HitLanded` utilisé par le combo et les statistiques ; un coup paré ne
déclenche pas le « gros » hit-stop. `Knockable` gère les effets de
contrôle du personnage ; son implémentation n'a pas été auditée en
totalité dans cette passe.

### 6.6 Combo et hit-stop

`ComboTracker` suit les coups du héros, les dégâts du combat et le
meilleur combo. Il réinitialise les données à chaque rencontre et
applique une réduction de dégâts sur les très longs combos.

`GameManager` expose un hit-stop temporaire en modifiant
`Time.timeScale`, ainsi qu'une pause générale pour les menus (`Paused`,
qui annule aussi tout hit-stop en cours). Les menus mémorisent l'image
où ils se ferment (`UiKit.LastCloseFrame`) : les contrôles du jeu restent
verrouillés jusqu'à la fin de cette image, pour que la touche qui ferme
un menu ne déclenche pas aussi une action du jeu (l'ordre des `Update`
n'est pas garanti).

### 6.7 Artes

`ArteData` est un ScriptableObject paramétrable. Outre les paramètres de
combat, il porte ses métadonnées de bibliothèque : identifiant,
propriétaire (`ArteOwner`), standard ou technique, emplacement
directionnel, niveau de déblocage, élément et indicateur `mystic`.

`ArteDatabase` choisit, pour un propriétaire, un type et un emplacement,
l'arte débloqué du plus haut niveau (`Best`), remplit les emplacements
d'un équipement (`FillLoadout`), liste les artes qu'un passage de niveau
débloque (`NewlyUnlocked`) et valide les données.

`ArteCaster` gère les emplacements standard/technique (quatre chacun,
forcés par `OnValidate`), le coût en TP, le cooldown, le buffer de
commande (0,2 s), les interruptions et l'équipement automatique depuis
`ArteDatabase` à chaque changement de niveau.

`ArteExecutor` exécute les effets. Les effets sont dispatchés selon
`ArteKind` :

-   `GroundWave` ;
-   `AreaAtTarget` ;
-   `Melee` ;
-   `Launcher` ;
-   `Projectile` ;
-   `Strike` ;
-   `Heal`.

`Melee`, `Strike` et `AreaAtTarget` acceptent plusieurs coups (`hits`) ;
`ArteExecutor.Duration` calcule la durée du lancer en conséquence. Les
effets de zone et projectiles délèguent à des composants dédiés
(`AreaBlast`, `ArteProjectile`). `AreaBlast` rend ses touches par un
rappel (les TP gagnés sont donc crédités même si le lanceur a repris la
main) et signale sa fin ; l'option `waitForImpact` fait attendre
`ArteExecutor` jusqu'à l'impact, par défaut elle est désactivée. Le
comportement précis de chaque sous-composant n'a pas été entièrement
détaillé ici.

Le champ élémentaire de l'arte est décrit dans le code comme
informatif/visuel pour le moment. Les résistances et faiblesses
élémentaires sont prévues mais non établies comme système opérationnel.
Le booléen `mystic` exclut les artes mystiques du chargement automatique
; ils ne sont pas encore branchés au jeu.

## 7. IA

### 7.1 Alliés

`AllyAI` définit les rôles `Fighter`, `Mage` et `Healer`.

-   Le combattant se rapproche de la cible, attaque, et lance son arte
    dans une partie de ses attaques lorsqu'il a les TP.
-   Le mage conserve une distance de combat et lance ses artes.
-   Le soigneur suit le groupe et soigne lorsque le ratio de PV le
    justifie ; cette décision est indépendante de la présence d'un
    ennemi ciblé.

Quand un `owner` de bibliothèque est défini, l'allié lit ses
statistiques (PV, TP, attaque, défense, vitesse) dans sa fiche de
personnage, choisit son arte selon son propre niveau (`RefreshArte`) et
se met à jour lorsque l'équipement ou les compétences changent ou qu'il
monte de niveau. `ArteOwner.Any` conserve un comportement basé sur les
valeurs assignées dans l'inspecteur.

### 7.2 Ennemis

`EnemyAI` recherche périodiquement un personnage joueur vivant, poursuit
à portée d'aggro et attaque à portée. Le boss peut posséder une super
armure et une attaque de zone périodique. La mort peut déclencher la
conquête d'un `WorldData`.

Les ennemis posés à la main dans une scène sont configurés dans
l'inspecteur ; ceux des donjons sont fabriqués à l'exécution par
`EnemyFactory` à partir d'une fiche `EnemyData`. La fabrique crée
l'objet inactif, y ajoute les composants, règle leurs champs, puis
l'active : les `Awake` (qui chargent le sprite) lisent ainsi les bonnes
valeurs.

## 8. Progression et économie

### 8.1 Modèle de données

`PartyData` est le conteneur sérialisable :

-   version de données ;
-   membres ;
-   inventaire ;
-   galds ;
-   mondes conquis.

`CharacterState` contient l'identifiant, le niveau, l'expérience, les
points de compétence, les compétences apprises et les identifiants
d'équipement.

### 8.2 Calcul des statistiques

`StatBlock` représente PV, TP, ATK, DEF et VIT. `PartyModel.Compute()`
combine :

1.  statistiques de base et croissance du `CharacterData` ;
2.  équipement porté ;
3.  modificateurs des compétences.

`CharacterStats` dérive le multiplicateur de dégâts infligés (ATK/100 ×
bonus), le multiplicateur de dégâts reçus (100 / (100 + DEF)) et le
multiplicateur de vitesse. `PartyModel.Preview()` calcule les
statistiques qu'aurait un personnage avec un autre équipement, sans rien
modifier (comparaisons du menu et de la boutique).

### 8.3 Progression

`PartyModel.AddExp()` applique les bonus d'expérience, gère plusieurs
montées de niveau et déclenche `LevelUp`. `AwardExp()` distribue une
récompense à tous les membres du groupe.

La formule d'expérience actuelle est `40 + niveau × 30`. Un point de
compétence est accordé par niveau gagné après le niveau initial.

### 8.4 Équipement et compétences

Le modèle vérifie le type d'objet, le propriétaire autorisé, le niveau
requis et la présence dans l'inventaire. L'équipement remplacé retourne
dans l'inventaire.

Les compétences peuvent vérifier un propriétaire, un niveau, un
prérequis et un coût en points. `RefundSkills()` rend les points
dépensés.

### 8.5 Sauvegarde

`PartyManager.Save()` :

-   copie la liste des mondes conquis dans `PartyData` ;
-   sérialise `PartyData` avec `JsonUtility.ToJson` ;
-   écrit le fichier `save.json` dans `Application.persistentDataPath`.

Les points d'appel visibles comprennent le menu système, l'auberge et la
fontaine d'une salle de repos de donjon. Aucun mécanisme d'auto-sauvegarde
périodique n'a été confirmé dans les scripts examinés. « Nouvelle
partie » supprime le fichier, reconstruit le modèle et recharge le Hub.

Le champ `PartyData.version` existe, mais aucun mécanisme de migration
de versions n'a été confirmé dans cette inspection. L'état d'une
expédition de donjon (plan, salles visitées) n'est pas sauvegardé.

## 9. Mondes, Hub et scènes

### 9.1 WorldData et portails

`WorldData` contient le nom du monde, une description, `sceneName`, un
niveau recommandé et, facultativement, une `DungeonConfig`.

`PortalTravel.TryTravel()` vérifie :

-   la présence de la donnée de destination ;
-   la présence d'un `sceneName` ;
-   la disponibilité de la scène dans les scènes chargées par Unity.

En cas de succès il mémorise le monde dans `GameManager.CurrentWorld`
puis charge la scène ; en cas d'échec il journalise la cause. Le portail
automatique (`PortalTravel`, déclenché en marchant dedans) et les
interactions du Hub utilisent la même fonction.

### 9.2 Hub

`HubController` détecte le point d'interaction le plus proche parmi les
`HubInteractable`, affiche son étiquette et son invite, et exécute
l'action. Les actions standard sont boutique, auberge, fiches du groupe et
portail ; un `HubInteractable` peut aussi porter un rappel (`onInteract`)
et un texte d'invite : le donjon s'en sert pour créer coffres, fontaines
et sorties par code. Le même contrôleur sert donc le Hub et le donjon.

`HubUI` gère les interfaces boutique/auberge. `GameMenu` gère les
onglets statut, équipement, compétences, objets et système. `NpcSprite`
affiche un PNJ : un sprite fixe, invulnérable et dormant (ignoré par le
système de combat), qui se tourne vers le héros.

Le Hub généré contient trois PNJ et deux portails : les Catacombes
(donjon) et l'Arène d'entraînement.

### 9.3 Génération des scènes

`Assets/_Project/Editor/GameSetupMenu.cs` expose des commandes d'éditeur :

-   importer les sprites (menu 0) ;
-   créer l'arène de test (menu 2) ;
-   créer le Hub (menu 3) ;
-   créer le donjon (menu 4).

Le générateur crée des acteurs, les composants, les rencontres, les
décors, les PNJ, les portails, la caméra et les données de monde. Il
ajoute chaque scène aux Build Settings et l'active ; le Hub est placé en
première position (scène de démarrage du jeu compilé), les autres à la
suite. Les mondes sont créés ou complétés : Catacombes reçoit la scène
`Dungeon` et sa configuration de donjon.

**État versionné constaté (dépôt consulté le 26 novembre 2026, avant la
révision 0.2) :**

-   `Assets/_Project/Scenes/TestArena.unity` est présent ;
-   `ProjectSettings/EditorBuildSettings.asset` référence `TestArena.unity`
    et `Assets/Scenes/SampleScene.unity` ;
-   `Assets/_Project/Scenes/Hub.unity` n'apparaît pas dans l'arborescence
    consultée ;
-   `Catacombes.asset` versionné a `sceneName` vide.

Le Hub et le donjon sont donc des scènes que les outils d'éditeur savent
générer, pas des fichiers de scène livrés dans l'état du dépôt inspecté.

### 9.4 Donjons

**Données.**

-   `EnemyData` : fiche d'ennemi (PV, vitesse, dégâts, équilibre, clips,
    palier, boss, récompenses).
-   `RoomTemplate` : salle dessinée à la main (type, taille, décors,
    emplacements d'ennemis, points d'intérêt, sorties possibles sous forme
    de masque `ExitMask`, poids). Coordonnées relatives au centre.
-   `DungeonConfig` : nombre de salles, probabilité de boucles, nombre de
    trésors et de repos, liste de modèles, réserve d'ennemis, boss,
    paramètres de difficulté, identifiant de l'objet clé. `Validate`
    signale les incohérences (type sans modèle, salle sans emplacement,
    décor hors de la salle, etc.).

**Générateur (`DungeonGenerator`, pur C#).** `Generate(config, graine)`
est déterministe (un `System.Random` par appel) :

1.  croissance en arbre sur une grille, depuis la case (0, 0) : chaque
    nouvelle salle touche exactement une salle existante, les salles
    profondes étant favorisées ;
2.  le boss est une impasse parmi les plus éloignées du départ ;
3.  quelques boucles relient des salles voisines (jamais le boss) ;
4.  les profondeurs sont recalculées (parcours en largeur) ;
5.  types : départ, boss, trésors dans des impasses (à défaut dans des
    couloirs), l'un d'eux porteur de la clé ; repos au plus près de la
    mi-profondeur du boss ; le reste en combat, au moins une salle de
    combat étant conservée ;
6.  la porte du boss est verrouillée des deux côtés ;
7.  chaque salle reçoit une graine propre et un modèle du bon type dont
    les sorties couvrent ses portes (repli sur une salle de combat si
    aucun modèle de ce type ne convient).

`EnemyPicker` choisit les ennemis d'une salle avec la graine de la salle
(paliers jusqu'à `1 + profondeur / depthPerTier`, paliers élevés plus
fréquents ; boss et renforts pour une salle de boss) et calcule le
multiplicateur de force. `ToAscii` dessine le plan en texte.

**Exécution (`DungeonController`).** Au démarrage, il choisit la
configuration (monde courant, sinon valeur par défaut), la graine
(forcée, ou celle de la configuration, ou aléatoire) et génère le plan.
Une seule salle existe à la fois : `BuildRoom` crée sol, mur du fond,
collisions, décors, marques de portes, contenu selon le type, puis
`EnterRoom` place le groupe.

-   Portes : détectées par la position du héros (zones au milieu des
    bords), sans colliders de déclenchement ; couleur selon l'état
    (ouverte, combat en cours, clé requise).
-   Transition : fondu au noir (0,25 s dans chaque sens), construction de
    la salle suivante, téléportation du héros et des alliés (le
    `CharacterController` est désactivé le temps du déplacement), caméra
    recollée (`CameraFollow.SnapToTarget`), contrôles verrouillés
    (`DungeonController.Transitioning`).
-   Interactions : coffre, fontaine, sortie et portail de sortie sont des
    `HubInteractable` créés par code.
-   Butin d'un coffre : tiré avec la graine de la salle (galds, potions,
    parfois un équipement dont le niveau requis n'excède pas celui du
    héros plus deux, clé si la salle en est porteuse).
-   État de salle (visitée, terminée, coffre ouvert, fontaine utilisée)
    porté par le `RoomNode` pendant l'expédition.

**HUD (`DungeonHud`).** Mini-carte (salles découvertes, types des salles
visitées, portes verrouillées, clé), message et fondu.

**Contenu fourni (`DungeonCatalog`).** 10 fiches d'ennemis, 14 modèles de
salles et la configuration « Les Catacombes » (7 à 10 salles). Les
assets existants ne sont jamais écrasés ; les listes de la configuration
ne sont remplies que si elles sont vides.

**Points d'extension.** Nouveaux modèles de salle (aucun code) ; autres
configurations de donjon reliées à d'autres mondes sur la même scène ;
nouveaux types de salle (à ajouter à `RoomType`, au générateur et à
`BuildRoom`) ; état d'expédition sauvegardable (le plan se régénère à
partir de la graine, qui est journalisée).

## 10. Animation et rendu des sprites

### 10.1 Données d'animation

`AnimData.cs` définit :

-   `AnimFrame` : sprite, durée, décalage, rotation, échelle, transition, teinte et événement ;
-   `AnimClip` : séquence de frames, boucle, durée et temps des événements ;
-   `AnimSet` : dossier de sprites, sens d'origine et liste de clips.

### 10.2 Chargement

`AnimLibrary` charge les fichiers `Resources/Animations/<nom>.json` et
met en cache les sets et sprites. Les noms de sprites peuvent proposer
des alternatives séparées par `|`, ce qui permet un fallback si une
frame n'est pas encore générée.

### 10.3 Lecture

`AnimPlayer` est un lecteur de clips qui maintient une pose, interpole
entre les frames, gère les boucles et déclenche les événements.
`SpriteActor` applique la pose au rendu et les classes spécialisées
choisissent les clips selon l'état du personnage.

Les animations du héros et des créatures sont stockées en JSON, et non
codées exclusivement dans des Animator Controllers.

### 10.4 Synchronisation gameplay/animation

Les événements `hit` et `release` servent à aligner l'impact d'une
attaque ou la libération d'un arte avec l'animation. D'autres événements
tels que `step` et `land` peuvent déclencher des effets.

### 10.5 Rendu pixel-perfect et effets

-   `PixelView` fournit la caméra mise en cache et le calage des
    positions sur la grille de pixels de l'écran ; ses valeurs sont
    réinitialisées au démarrage.
-   `CameraFollow` en mode pixel-perfect garde une rotation fixe, déduite
    du décalage, pour que la grille de pixels ne tourne pas pendant les
    déplacements ; `SnapToTarget` recolle la caméra après une
    téléportation.
-   `Fx` recycle les effets à durée finie et les images rémanentes
    (réserve d'objets), et ne relit pas un sprite introuvable à chaque
    appel.
-   `AnimLibrary` met en cache les sprites par ensemble d'animation et
    par nom (sans construire de chaîne à chaque image) ; `AnimFrame`
    analyse sa teinte une seule fois.

## 11. Direction artistique et pipeline ComfyUI

### 11.1 Organisation AssetPack

`AssetPack` sépare :

-   sources originales ;
-   sprites préparés à la norme ;
-   images envoyées à ComfyUI ;
-   sorties générées ;
-   images prêtes à être copiées dans Unity ;
-   workflows JSON ;
-   configurations de personnage et guides de pose ;
-   scripts de préparation, génération, import et standardisation.

### 11.2 Normes graphiques

`AssetPack/SPRITE_STANDARD.md` fixe notamment :

-   PPU 24 pour le pixel-art principal ;
-   résolution de référence 320×180 ;
-   héros 64×64 avec hauteur visuelle debout d'environ 48 px ;
-   ennemis/alliés 32×32 ;
-   boss 48×48 ;
-   tuiles 32×32 ;
-   effets 64×64 avec PPU 64 ;
-   filtrage point, pas de mipmaps ni compression.

### 11.3 Workflows présents

Le dépôt contient plusieurs workflows ComfyUI, notamment :

-   `face-pixel.json` ;
-   `hero_pose.json` ;
-   `opencontrol.json` ;
-   `img2img.json` ;
-   `img2img_controlnet.json` ;
-   `pixelArt.json` ;
-   `sprite_txt2img.json`.

Le script `run_pose.py` utilise par défaut `hero_pose.json`, la
configuration `characters/hero.json` et les poses `hero_poses.json`. Il
charge une référence, un guide de pose et des paramètres de génération,
puis envoie les frames à ComfyUI. `ingest.py` détoure le fond, réduit à
la grille, quantifie la palette et peut copier les images dans
`Assets/_Project/Resources/Sprites`.

### 11.4 Limites constatées du pipeline

-   Le fichier de configuration du héros référence
    `AssetPack/reference/villain_mercenary_locked_reference.png`, qui
    n'apparaît pas dans l'arborescence consultée.
-   La configuration versionnée de `hero.json` utilise un checkpoint et
    un LoRA nommés explicitement. Leur présence locale et leur licence
    ne sont pas vérifiées par le dépôt.
-   Le workflow `face-pixel.json` contient un prompt hérité qui nomme
    Kratos Aurion et Tales of Symphonia. C'est un point de vigilance
    pour l'identité originale du jeu et une future distribution
    commerciale.
-   Aucun service de base de données reliant les portraits et les
    sprites de personnages n'a été identifié dans le dépôt.
-   La demande de maintenir une graine commune entre portrait et
    sprite/characterpixel est un objectif de pipeline à
    satisfaire/valider, pas une intégration BDD déjà démontrée.

Les workflows existants sont documentés comme ressources du projet. Ce
SDD ne prescrit pas leur remplacement.

## 12. Outils d'éditeur

### 12.1 GameSetupMenu

Génère les scènes de démonstration (arène, Hub, donjon) et les ajoute aux
Build Settings (le Hub en première position). Certaines opérations de
génération avertissent et demandent confirmation lorsqu'une scène existe
déjà, car sa recréation écrase les modifications manuelles de cette
scène.

### 12.2 LibraryCatalog

Génère les assets de bibliothèque d'artes, compétences, personnages,
objets et leurs bases. Le commentaire du catalogue précise qu'un asset
existant n'est pas écrasé pour préserver les réglages d'équilibrage ;
les métadonnées du catalogue peuvent être resynchronisées. Une commande
de réinitialisation, avec confirmation, remet les valeurs par défaut.

Il expose aussi la validation (menu « Valider la bibliothèque et les
mondes ») : bases d'artes, compétences, objets, personnages,
configurations de donjon, et destinations de monde présentes dans les
Build Settings ; et une commande qui liste le catalogue dans la Console.

### 12.3 DungeonCatalog

Génère les fiches d'ennemis, les modèles de salles et la configuration
« Les Catacombes », et offre un aperçu de cinq plans générés dans la
Console (légende : S départ, C combat, T trésor, K trésor avec la clé, R
repos, B boss, # porte verrouillée).

### 12.4 SpriteImporter

Le dépôt comprend un importeur de sprites et un fichier de configuration
`SpritePack.json`, mis en cache tant que le fichier ne change pas. Le PPU
par défaut d'un dossier absent de la configuration est 24 et un
avertissement signale une configuration manquante ou illisible. Les
paramètres précis d'import doivent être lus avec l'outil avant de les
modifier.

## 13. Tests

Le dépôt contient 88 tests EditMode répartis sur huit fichiers :

| Fichier | Tests | Domaine |
|---|---|---|
| `AnimPlayerTests` | 9 | lecteur d'animation, évènements, boucles, teintes |
| `ArteDatabaseTests` | 14 | base d'artes, évolutions, équipement automatique, validation |
| `ArteIntentTests` | 3 | impulsion de direction en déplacement libre |
| `CatalogDatabaseTests` | 7 | bases de personnages et d'objets, boutique |
| `DungeonGeneratorTests` | 16 | invariants du plan sur des centaines de graines, déterminisme, choix des modèles, ennemis, difficulté, validation |
| `HealthTests` | 9 | dégâts, invulnérabilité, mort, garde, équilibre, armure, soins |
| `PartyModelTests` | 21 | nouvelle partie, statistiques, équipement, compétences, expérience, inventaire, version, aller-retour JSON |
| `SkillDatabaseTests` | 9 | bonus, filtres, prérequis, validation |

Les tests de génération de donjon vérifient notamment : nombre de salles,
cases uniques, portes symétriques, connexité, départ, boss en impasse,
porte verrouillée unique vue des deux côtés, clé unique dans un trésor,
modèles couvrant les portes, déterminisme, tailles minimales, 0 % et 100 %
de boucles.

Les tests de `PartyModel` et de `Health` exercent la logique sans scène.
Les tests écrits dans la révision 0.2 n'ont pas été exécutés par son
auteur : le Test Runner d'Unity doit être lancé. L'algorithme du
générateur a en outre été vérifié hors Unity par un portage fidèle sur
21 000 plans (7 configurations × 3 000 graines), ce qui ne remplace pas
l'exécution des tests dans l'éditeur. L'existence des tests ne prouve pas
à elle seule la réussite d'une compilation ou d'une exécution en
environnement cible.

## 14. Contraintes, dette et points à vérifier

### 14.1 Écarts de documentation

Le README annonce encore la sauvegarde et plusieurs menus comme non
réalisés, alors que le code contient déjà `PartyManager.Save`,
`GameMenu` et `HubUI`. Le README doit donc être considéré comme non
fiable pour le statut détaillé des fonctionnalités.

### 14.2 Scènes et configuration de lancement

-   Hub et donjon sont générés par les outils d'éditeur ; leur
    versionnement est une décision ouverte.
-   Les outils ajoutent et activent leurs scènes dans les Build Settings
    (le Hub en première position) ; la scène `SampleScene` du dépôt
    consulté peut rester dans la liste.
-   La donnée Catacombes avait un `sceneName` vide dans l'asset versionné
    avant la révision ; les menus 3 et 4 le renseignent.
-   Le démarrage réel du jeu dépend donc de la configuration Unity
    locale et/ou de l'exécution des outils de génération ; la vérification
    en build reste à faire.

### 14.3 Données et persistance

-   La sauvegarde est un JSON local.
-   Un champ de version existe, mais aucune migration n'a été
    identifiée.
-   La progression de conquête est écrite lors de la sauvegarde, pas au
    moment exact où le boss tombe.
-   Les bases de données personnages/objets sont créées par les outils
    d'éditeur et doivent être vérifiées dans un projet Unity généré.
-   Une expédition de donjon n'est pas sauvegardée : mort ou sortie
    ramène au Hub et le plan est régénéré à l'entrée suivante.

### 14.4 Dépendances et couplages

-   Plusieurs systèmes utilisent des registres statiques (`Health.All`,
    `EnemyAI.All`, `AllyAI.All`, `HubInteractable.All`).
-   Les gestionnaires globaux sont des singletons persistants.
-   Le gameplay dépend de composants Unity et d'événements statiques
    pour relier les impacts, le combo et les contrôleurs.
-   `BattleManager.ControlsLocked` agrège plusieurs états d'interface
    et de jeu (résultats, menus, boutique, fermeture de menu,
    transition de salle) lus par les contrôleurs ; ces états sont des
    statiques réinitialisés au démarrage.
-   Les classes `PartyModel` et `DungeonGenerator` et les tests associés
    constituent une séparation métier utile déjà existante.
-   Les menus en `OnGUI` lisent les touches dans `Update` et ne dessinent
    que dans `OnGUI` (l'état de l'entrée n'est pas fiable dans `OnGUI`).

Ces observations sont descriptives ; elles ne constituent pas une
demande de refonte.

### 14.5 Audio et validation de production

Aucun pipeline audio complet n'a été identifié. Les tests de build, de
performance, de contrôleurs, de sauvegarde sur plusieurs versions et de
validation sur plateformes cibles restent à planifier.

### 14.6 Limites du donjon et de l'interface

-   Les visuels du donjon sont provisoires ; la caméra n'est pas bornée à
    la salle.
-   L'équilibrage (nombre d'ennemis, difficulté par profondeur, butin,
    prix) est un prototype.
-   Les décors solides doivent rester à l'écart des portes (le catalogue
    et la validation le signalent partiellement : seuls les décors hors
    de la salle sont détectés).
-   Les interfaces en `OnGUI` allouent de la mémoire à chaque image ; les
    menus se pilotent au clavier et à la manette, pas à la souris.
-   Les causes de performance n'ont pas été mesurées (voir §10.5 pour les
    mesures de prévention).

## 15. Glossaire technique

-   **Runtime :** code exécuté pendant le jeu.
-   **EditMode :** tests et outils exécutés dans l'éditeur Unity.
-   **ScriptableObject :** format d'asset Unity pour les données
    configurables.
-   **Resources :** système Unity de chargement d'assets par chemin.
-   **PPU :** pixels par unité Unity.
-   **ControlNet/OpenPose :** guidage de génération d'image par pose.
-   **Hit-stop :** arrêt/ralentissement très bref du temps pour
    renforcer l'impact.
-   **Build Settings / Build Profiles :** liste des scènes incluses et
    disponibles au chargement.

-   **Graine :** entier qui initialise le générateur aléatoire ; la même
    graine et la même configuration redonnent le même plan.
-   **Modèle de salle (`RoomTemplate`) :** salle dessinée à la main que le
    générateur assemble.
-   **Assembly (asmdef) :** unité de compilation Unity ; ici
    `Game.Runtime` et `Game.Tests.EditMode`.
-   **`BattleMovement` :** mode de déplacement en combat, libre ou
    linéaire.

## 16. Historique des révisions

| Révision | Date | Contenu |
|---|---|---|
| 0.1 | 26 novembre 2026 | Version initiale, établie sur l'état de la branche `main`. |
| 0.2 | 27 novembre 2026 | Ajout de l'architecture des donjons (§9.4), du déplacement libre (§6.3), des adaptateurs de groupe (§5.2), du rendu et des effets (§10.5), des assemblies (§3.3), des outils et tests (§12, §13), des limites (§14) ; tableaux convertis au format Markdown standard. |
