# GDD --- Game Design Document

## Le Vilain Isekai

> Document de conception du jeu. Il décrit la vision connue, les
> mécaniques présentes dans le dépôt et les intentions encore à
> préciser. Il ne remplace pas une validation narrative ou un test en
> jeu.

-   **Projet :** Game-Unity
-   **Titre de travail observé :** Le Vilain Isekai
-   **Genre :** Action RPG 2D à combats en temps réel
-   **Référence de combat :** LMBS (*Linear Motion Battle System*), dans
    l'esprit des Tales of
-   **Plateforme / moteur :** Unity
-   **État de référence :** branche `main`, dépôt consulté le 26
    novembre 2026 ; mise à jour (révision 0.2, 27 novembre 2026) avec le
    code livré ensuite : déplacement libre en combat, donjons
    multi-salles, Hub à deux portails
-   **Statut du document :** base de conception à valider (révision 0.2)

------------------------------------------------------------------------

## 1. Vision du jeu

Le joueur incarne un vilain réincarné dans un autre monde. Il évolue
dans un univers fantastique, affronte des groupes de monstres, progresse
avec son groupe et cherche à conquérir des mondes en vainquant leurs
gardiens et leurs boss.

L'expérience repose sur trois piliers :

1.  **Un combat d'action lisible et technique** : déplacement libre
    autour de la cible (ou sur une ligne de combat en option), ciblage,
    attaques enchaînées, artes, garde, équilibre et Overlimit.
2.  **Une progression de groupe** : personnages spécialisés, expérience,
    équipements, compétences passives choisies par le joueur, objets et
    ressources.
3.  **Une conquête progressive** : exploration de zones et de donjons,
    rencontres, boss associés à un monde et accès à d'autres lieux par
    portails.

Le jeu est actuellement un prototype jouable centré sur une arène de
test, un Hub et un donjon généré, avec un ensemble de systèmes de
combat et de progression. Le contenu narratif, la structure complète
des mondes et la durée de campagne ne sont pas définis dans les
éléments vérifiés.

## 2. Identité et périmètre

### 2.1 Identité connue

-   Le README nomme le projet « Le Vilain Isekai ».
-   Le protagoniste est décrit comme un vilain réincarné dans un autre
    monde.
-   Le principe central annoncé est la conquête de monstres, de donjons
    et de boss de monde.
-   Le combat utilise une représentation 2D en sprites dans un
    environnement de jeu 2.5D.

Le nom définitif, le nom propre du protagoniste, le ton exact, les
factions, la géographie, les enjeux narratifs et la fin du jeu restent
**à définir**.

### 2.2 Périmètre de ce GDD

Ce document décrit :

-   les systèmes déjà identifiables dans le code ;
-   le contenu de test et les personnages explicitement configurés ;
-   les fonctions annoncées comme objectifs mais non démontrées comme terminées ;
-   les décisions de conception qui restent ouvertes.

Il ne présume pas de scènes, de personnages, de quêtes ou de
fonctionnalités absents du dépôt.

## 3. Histoire et univers

### 3.1 Point de départ connu

Le joueur incarne un vilain réincarné dans un autre monde. La conquête
est le moteur de progression annoncé. Le dépôt ne fournit pas encore de
scénario détaillé vérifiable : aucune chronologie, aucun synopsis
complet, aucun dialogue de campagne ni aucune conclusion canonique ne
sont établis par les éléments consultés.

### 3.2 Éléments narratifs à définir

-   Identité et passé du protagoniste avant sa réincarnation.
-   Cause et circonstances de la réincarnation.
-   Monde d'arrivée et règles de cet univers.
-   Sens exact de la « conquête » : domination militaire, politique,
    magique, territoriale ou combinaison de ces axes.
-   Factions, peuples, antagonistes et alliés.
-   Conséquences de la conquête sur les mondes visités.
-   Progression dramatique, révélations, choix éventuels et dénouement.

Ces points ne doivent pas être présentés comme des faits acquis avant
validation.

## 4. Personnages et groupe

### 4.1 Protagoniste

Le personnage contrôlé est désigné « Vilain » dans les scripts et l'interface. Le code lui attribue :

-   déplacement et saut ;
-   attaques normales en combo de trois coups ;
-   artes standards et techniques ;
-   ciblage ;
-   garde normale et garde parfaite ;
-   objets consommables ;
-   jauge et activation d'Overlimit ;
-   progression par niveau, équipement et compétences.

Le profil narratif détaillé et l'identité visuelle définitive restent à
valider. L'AssetPack contient une configuration de génération décrivant
un mercenaire adulte masculin aux cheveux rouges, armure sombre,
écharpe/cape rouge rouille et épée. Cette configuration est une donnée
de pipeline, pas une validation définitive du canon du personnage.

### 4.2 Alliés

Trois rôles d'alliés IA sont explicitement présents :

| Allié de démonstration | Rôle | Comportement principal |
|---|---|---|
| Chevalier | Fighter | Se rapproche de la cible, attaque au corps à corps et peut utiliser un arte offensif |
| Mage | Mage | Maintient une distance, lance des artes techniques offensifs |
| Soigneuse | Healer | Suit le groupe et lance des soins lorsque les PV du groupe sont suffisamment bas |

Les noms visibles dans l'arène générée sont Chevalier, Mage et
Soigneuse. Leur personnalité, leur histoire, leur relation au
protagoniste, leurs arcs narratifs et leurs éventuelles quêtes sont à
définir.

Le système de fiches autorise des personnages de groupe définis par
données, avec identifiant, rôle propriétaire d'artes, statistiques de
base, croissance, niveau de départ, équipement initial et présence au
début de partie. Le nombre définitif de membres et les conditions de
recrutement ne sont pas établis.

## 5. Boucle de jeu

### 5.1 Boucle de combat existante

1.  Le joueur se déplace dans une zone.
2.  Une `EncounterZone` détecte son approche.
3.  Les ennemis associés à cette rencontre deviennent actifs.
4.  Le combat commence.
5.  Le joueur et ses alliés combattent jusqu'à la défaite de tous les
    ennemis de la rencontre.
6.  Le jeu attribue l'expérience et les galds configurés.
7.  Un écran de victoire affiche les résultats.
8.  Le joueur reprend le contrôle de la zone.

### 5.2 Boucle de progression existante

-   Les victoires accordent de l'expérience au groupe.
-   Les niveaux augmentent les statistiques selon les fiches de
    personnage.
-   Chaque niveau gagné donne un point de compétence.
-   Les artes sont débloqués par niveau et peuvent remplir
    automatiquement les emplacements du personnage.
-   L'équipement modifie les statistiques et peut apporter des bonus.
-   Les galds servent aux achats, aux repos et à la réinitialisation des
    compétences.
-   Les consommables restaurent une partie des PV.

### 5.3 Boucle de conquête

Un ennemi peut référencer un `WorldData`. Lorsqu'il meurt, il peut
déclarer ce monde conquis. Le boss du donjon « Les Catacombes » et celui
de l'arène de test sont configurés avec cette fonction.

La conquête est enregistrée dans l'état de jeu et intégrée aux données
sauvegardées lorsque la sauvegarde est écrite (et non à la mort du boss
elle-même). Le dépôt ne permet pas encore de décrire une campagne
complète de conquête, ses conséquences ou ses conditions de victoire
finales.

### 5.4 Boucle d'expédition en donjon

1.  Le joueur franchit le portail du Hub ; un plan de donjon est généré.
2.  Il traverse le donjon salle par salle : chaque porte franchie
    déclenche un fondu au noir puis la salle suivante.
3.  Dans une salle de combat, la rencontre démarre à l'entrée et les
    portes restent verrouillées jusqu'à la victoire.
4.  Dans une salle de trésor, un coffre donne du butin ; l'un d'eux
    contient la clé du gardien.
5.  Dans une salle de repos, une fontaine soigne le groupe et
    sauvegarde, une seule fois.
6.  La porte du boss s'ouvre avec la clé ; sa défaite conquiert le monde
    et ouvre un portail de sortie.
7.  La sortie, comme la mort du héros, ramène au Hub. Un nouveau plan est
    généré à l'entrée suivante : une expédition n'est pas reprise.

## 6. Combat --- système LMBS

### 6.1 Espace de combat et déplacement

Le joueur verrouille une cible (le ciblage retient les ennemis actifs,
vivants et à portée). La rencontre se joue dans un espace spatial avec
profondeur, vu par une caméra pixel-perfect, avec des sprites 2D orientés
vers la caméra. Deux modes de déplacement sont disponibles ; le choix est
mémorisé d'une session à l'autre :

-   **Libre (mode par défaut) :** toutes les directions, comme hors
    combat. Le héros garde la cible en face en se déplaçant : il tourne
    autour d'elle.
-   **Linéaire (LMBS classique) :** le joueur avance ou recule le long
    de l'axe entre le héros et la cible. La course libre (Maj) permet de
    quitter temporairement cette ligne.

Une commande dédiée (F, ou clic du stick gauche) bascule entre les deux
modes et affiche un message. En mode libre, la course libre devient une
course plus rapide. Le saut ajoute une composante verticale.

Haut, bas et avant servent aussi à marcher : §6.4 décrit comment un arte
directionnel se distingue de la marche.

### 6.2 Attaques normales

L'attaque normale déclenche un combo de trois coups :

-   le coup suivant est choisi selon le délai depuis la dernière attaque ;
-   les dégâts du troisième coup sont majorés ;
-   le coup réel est retardé pour correspondre à l'animation ;
-   une touche qui atteint un ennemi ouvre une fenêtre d'annulation.

### 6.3 Artes

Les artes sont définis par des assets `ArteData` (ScriptableObjects). Chaque arte peut préciser :

-   propriétaire ;
-   type standard ou technique ;
-   emplacement directionnel ;
-   niveau de déblocage ;
-   coût en TP, délai de recharge, anticipation et récupération ;
-   dégâts, équilibre, projection, mise à terre et nombre de coups ;
-   portée, rayon, vitesse de projectile, délai d'impact et soin ;
-   effet visuel, teinte et clip d'animation.

Les emplacements sont neutre, avant, haut et bas. Les artes standards
utilisent l'attaque + direction ; les artes techniques utilisent la
commande technique + direction. L'emplacement neutre standard correspond
à l'attaque normale.

Types d'effets présents dans le code : onde au sol, zone à la position
de la cible, mêlée multi-coups, lanceur/projection, projectile, frappe
ciblée et soin.

**Catalogue fourni (31 artes).** Le héros dispose de sept emplacements
(trois standards, quatre techniques), chacun avec trois évolutions
débloquées à des niveaux croissants (niveau 1, puis niveau 6 à 9, puis
niveau 12 à 15). Le Chevalier, le Mage et la Soigneuse disposent chacun
d'une chaîne de trois artes. Un mystic arte (« Néant absolu ») est
présent comme donnée mais n'est pas utilisable.

Les artes d'un même emplacement sont des évolutions : le niveau le plus
haut débloqué remplace les précédents. La frappe ciblée peut enchaîner
plusieurs éclairs. Un arte de zone rend la main au lanceur pendant que la
zone se charge (par défaut) ; une option permet de le bloquer jusqu'à
l'impact. Les touches d'un arte de zone sont comptées même si le lanceur
a déjà repris la main.

### 6.4 Enchaînements et annulations

-   Une attaque du héros qui touche peut ouvrir une fenêtre
    d'annulation.
-   Un arte peut être demandé légèrement avant que le personnage soit
    disponible : la demande est mémorisée brièvement.
-   Un arte peut annuler la récupération d'une attaque ou d'un arte qui
    a touché.
-   Un personnage qui subit un stagger pendant son incantation est
    interrompu.
-   Le compteur de combo suit les coups du joueur.
-   Les dégâts diminuent progressivement lors des combos très longs,
    avec un plancher configuré dans `ComboTracker`.

Les coups des alliés ne doivent pas être confondus avec les coups du
héros pour l'ouverture de cette fenêtre.

**Arte directionnel et déplacement libre.** En mode libre, haut, bas et
avant servent à marcher. Une direction n'est donc prise pour un arte que
si elle vient d'être poussée (moins de 0,25 s avant la touche d'attaque ou
de technique). En marchant, la touche d'attaque seule reste une attaque
normale et la touche de technique seule, la technique neutre. En mode
linéaire, la direction maintenue suffit.

### 6.5 PV, équilibre et défense

Le composant `Health` gère les PV, l'équilibre (*poise*), les dégâts,
les soins, la mort, la garde, la garde parfaite et la super armure.

-   La garde normale réduit les dégâts et neutralise les effets de
    stagger/projection.
-   Une garde déclenchée dans la fenêtre de timing prévue devient une
    garde parfaite et annule le coup.
-   La perte complète de l'équilibre provoque un stagger.
-   Une projection ou une mise à terre peut également provoquer un
    stagger.
-   La super armure ignore les effets de contrôle pendant sa durée.

### 6.6 Overlimit

La jauge augmente lorsque le héros inflige ou reçoit des dégâts. Une fois pleine, le joueur peut activer l'Overlimit :

-   TP disponibles sans dépense ;
-   dégâts augmentés ;
-   vitesse augmentée ;
-   durée limitée ;
-   effets visuels dédiés.

La valeur et les multiplicateurs sont des paramètres de gameplay dans le
code. Leur équilibrage final reste à valider.

### 6.7 IA ennemie et boss

L'IA ennemie :

-   recherche périodiquement une cible parmi les personnages de l'équipe du joueur ;
-   poursuit si la cible est dans sa zone d'aggro ;
-   déclenche une attaque après un délai de préparation ;
-   peut être interrompue par un stagger ;
-   peut posséder une super armure ;
-   peut utiliser une attaque de zone télégraphiée.

Le boss de démonstration est un Cyclope, avec super armure et onde de
choc périodique. Il ne représente pas encore une spécification complète
de boss à phases multiples.

Dans les donjons, les ennemis sont fabriqués à partir de fiches de
données (`EnemyData`) : PV, vitesse, dégâts, équilibre, palier de
profondeur, récompenses et comportement de boss. Le catalogue fourni
compte dix fiches : trois de palier 1 (slime, chauve-souris, rat),
quatre de palier 2 (araignée, cultiste, scorpion, diablotin), deux de
palier 3 (fantôme, brute) et le Gardien cyclope (boss, avec super armure
et onde de choc).

## 7. Progression, statistiques et compétences

### 7.1 Statistiques

Les cinq statistiques de base sont :

-   PV ;
-   TP ;
-   ATK ;
-   DEF ;
-   VIT.

ATK et VIT sont interprétées comme des valeurs de référence autour de
100, modifiées par les bonus. DEF réduit les dégâts reçus selon une
formule décroissante (dégâts × 100 / (100 + DEF)). Les statistiques
finales combinent base, croissance par niveau, équipement et
compétences.

Valeurs actuelles des quatre personnages (prototype, à équilibrer) :

| Personnage | PV | TP | ATK | DEF | VIT | Croissance par niveau (PV / TP / ATK / DEF) |
|---|---|---|---|---|---|---|
| Vilain | 200 | 100 | 100 | 10 | 100 | +25 / +6 / +8 / +2 |
| Chevalier | 150 | 60 | 90 | 20 | 100 | +20 / +3 / +7 / +3 |
| Mage | 90 | 80 | 110 | 5 | 100 | +12 / +5 / +9 / +1 |
| Soigneuse | 100 | 90 | 80 | 8 | 100 | +14 / +6 / +5 / +1,5 |

### 7.2 Expérience et niveaux

La formule actuellement codée pour l'expérience nécessaire au niveau
suivant est :

`EXP nécessaire = 40 + niveau × 30`

Tout le groupe reçoit l'expérience d'une victoire. Les bonus
d'expérience peuvent modifier la quantité reçue par personnage. Chaque
niveau attribue un point de compétence.

### 7.3 Compétences

Les compétences sont des données passives définies par `SkillData`.
Elles s'apprennent au choix du joueur : chaque niveau gagné donne un
point de compétence, et chaque compétence demande :

-   un propriétaire (personnage concerné) ;
-   un niveau minimum ;
-   un coût de 1 à 3 points ;
-   éventuellement un prérequis (une chaîne par branche) ;
-   des modificateurs de statistiques ou de progression.

Les bonus d'un même type s'additionnent. La réinitialisation, proposée à
l'auberge, rend tous les points dépensés contre un coût en gald (50 ×
niveau du personnage).

Le catalogue fourni compte 27 compétences : 15 pour le héros (cinq à
six branches : dégâts, vie et défense, énergie, mobilité, Overlimit,
expérience) et 4 pour chaque allié. Pour le héros, tout prendre coûterait
25 points alors qu'il en gagne 15 d'ici le niveau 16 : le joueur doit
choisir.

### 7.4 Artes déblocables

La bibliothèque d'artes associe des artes à un propriétaire, une
catégorie, une direction et un niveau de déblocage. Le chargement
automatique remplit les emplacements avec le meilleur arte disponible
selon les règles de la base.

## 8. Équipement, inventaire et économie

### 8.1 Emplacements

Trois emplacements d'équipement sont définis :

-   arme ;
-   armure ;
-   accessoire.

Les objets peuvent imposer un niveau minimum et une liste de personnages
autorisés. L'équipement remplacé retourne dans l'inventaire.

Le catalogue fourni compte 25 objets : 12 armes (une famille par
personnage, en trois paliers : départ, niveau 5, niveau 12), 5 armures
(une tunique pour tous, deux armures lourdes pour le héros et le
chevalier, deux robes pour le mage et la soigneuse), 6 accessoires
(dont la « Cape du vilain », réservée au héros), 1 consommable et 1 clé.

### 8.2 Consommables et clés

Le modèle d'objet prévoit les consommables. La potion de démonstration
(« Pomme gel ») est identifiée par `potion` et restaure 40 % des PV
maximum. Le joueur peut utiliser un objet en combat si les conditions
sont réunies ; le menu permet également de choisir un membre du groupe.

La « Clé du gardien » est un objet de type clé : elle ne se vend pas, ne
s'utilise pas depuis le menu et sert uniquement à ouvrir la porte du boss
d'un donjon.

### 8.3 Galds et services

Le modèle prévoit l'argent, les achats, les ventes et les prix. Le Hub
généré comprend :

-   une boutique : achat (liste filtrée sur ce que le personnage choisi
    peut équiper, avec comparaison des statistiques) et vente (moitié du
    prix) ;
-   une auberge : repos du groupe (25 gald), sauvegarde et
    réinitialisation des compétences ;
-   un accès aux fiches du groupe (l'archiviste) ;
-   deux portails : les Catacombes (donjon) et l'Arène d'entraînement.

Les coûts actuels (dont le repos et la réinitialisation) sont des
valeurs de prototype et ne sont pas nécessairement définitifs.

## 9. Mondes, zones et donjons

### 9.1 Données de monde

Un `WorldData` contient un nom, une description, un nom de scène, un
niveau recommandé et, facultativement, une configuration de donjon. Un
portail vérifie que la destination et la scène sont renseignées et
présentes dans les Build Settings, mémorise le monde choisi (le donjon
s'en sert pour savoir lequel générer), puis charge la scène ; sinon il
explique le problème dans la Console.

### 9.2 Contenu actuellement identifiable

-   `TestArena.unity` : arène de test comprenant plusieurs rencontres et
    un Cyclope, reliée au Hub par un portail de retour.
-   `Hub.unity` (générée) : aubergiste, marchand, archiviste et deux
    portails (Catacombes, Arène d'entraînement).
-   `Dungeon.unity` (générée) : scène unique qui génère le donjon du
    monde choisi par le portail.
-   Trois mondes (`WorldData`) : Les Catacombes (scène `Dungeon` et
    configuration de donjon), Le Hub et L'Arène.

Les scènes sont créées par des menus d'éditeur, qui les ajoutent au Build
Settings (le Hub en première position).

**Attention :** les fichiers de scène générés ne sont pas
nécessairement versionnés (décision ouverte), et le `WorldData`
Catacombes versionné avant cette révision avait un champ `sceneName`
vide, que les menus 3 et 4 renseignent. La configuration finale des
scènes doit donc être vérifiée dans Unity.

### 9.3 Donjons

Un donjon est une expédition : le joueur entre par un portail, traverse
des salles liées, puis en sort vainqueur ou vaincu. Chaque entrée génère
un nouveau plan.

**Construction.** Les salles sont dessinées à la main (taille, décors,
emplacements d'ennemis, point d'intérêt, sorties possibles) et assemblées
au hasard sur une grille : un arbre de salles avec quelques boucles. Une
salle n'est choisie que si elle sait porter toutes les portes
nécessaires. Les Catacombes comptent 7 à 10 salles tirées parmi 14
modèles (2 de départ, 6 de combat, 2 de trésor, 2 de repos, 2 de boss).

**Rôles des salles.**

| Rôle | Règle |
|---|---|
| Départ | Contient la sortie du donjon. |
| Combat | Rencontre à l'entrée ; portes verrouillées jusqu'à la victoire. |
| Trésor | Dans une impasse (deux par défaut) ; un coffre ; l'une porte la clé du gardien. |
| Repos | Une salle à mi-chemin ; une fontaine soigne le groupe et sauvegarde, une fois. |
| Boss | Impasse la plus éloignée du départ ; porte violette verrouillée par la clé ; le Gardien cyclope et au plus deux renforts. |

**Difficulté.** Plus on s'enfonce, plus des ennemis de paliers élevés
sont possibles, plus ils sont nombreux, et plus leurs PV et leurs dégâts
augmentent (+6 % par pas de profondeur dans la configuration fournie).
Les récompenses d'une salle sont la somme de celles de ses ennemis.

**Coffres.** Un coffre donne des galds, une ou deux Pommes gel, parfois
une pièce d'équipement adaptée au niveau du héros, et la clé du gardien
s'il en est le porteur.

**Navigation.** Une mini-carte montre les salles découvertes, leur type
une fois visitées, les salles voisines inconnues, les portes verrouillées
et la possession de la clé. Les changements de salle se font par un
fondu au noir. La sortie du donjon est possible depuis la salle de départ
et, une fois le boss vaincu, depuis sa salle ; la mort du héros ramène au
Hub.

**État actuel.** Les visuels du donjon sont provisoires (décors de
l'arène, sprites réemployés et teintés, portes en rectangles colorés). Un
seul donjon de contenu est fourni, mais plusieurs donjons peuvent partager
la même scène.

### 9.4 Objectifs de contenu non réalisés ou non confirmés

-   carte du monde ;
-   villes (plusieurs zones reliées, PNJ, boutiques) ;
-   mini-boss, pièges, salles secrètes et reprise d'une expédition ;
-   progression de conquête entre plusieurs mondes ;
-   contenu narratif et quêtes ;
-   diversité de boss et éventuelles phases ;
-   conditions de fin de campagne.

## 10. Direction artistique

### 10.1 Présentation

La direction visuelle actuellement documentée est un pixel-art RPG rétro, avec :

-   sprites à pixels nets ;
-   palette limitée ;
-   contours lisibles ;
-   effets visuels dédiés aux attaques ;
-   personnages et ennemis affichés en sprites 2D ;
-   environnement 2.5D et caméra pixel-perfect.

La direction artistique finale des personnages, du monde et des
interfaces reste à stabiliser.

**Direction retenue (27 novembre 2026).** Le propriétaire a décidé de
conserver le pixel-art 2.5D actuel et de l'enrichir (tuiles, lumières,
ombres) plutôt que de changer de style. L'ordre de travail prévu est :
donjons, villes, puis refonte graphique. Les visuels actuels du donjon et
du Hub sont des placeholders.

### 10.2 Normes de sprites versionnées

La norme `AssetPack/SPRITE_STANDARD.md` indique :

-   PPU de 24 pour héros, ennemis, alliés et décors pixel-art ;
-   résolution de référence 320×180 ;
-   héros : cadre 64×64, personnage debout d'environ 48 px ;
-   ennemis et alliés : cadres 32×32 ;
-   boss : cadre 48×48 ;
-   tuiles : 32×32 ;
-   effets : 64×64, PPU 64 ;
-   filtrage point, sans compression ni mipmaps ;
-   caméra orthographique pixel-perfect.

### 10.3 Animation

Le système du héros et celui des créatures reposent sur des clips JSON.
Une frame peut définir un sprite, une durée, un décalage, une rotation,
une échelle, une teinte, une transition et un événement. Les événements
d'animation peuvent synchroniser les dégâts ou la libération d'un arte
avec le visuel.

Le pipeline comprend des guides de pose OpenPose, une référence de
personnage, ComfyUI, un détourage du fond, une remise aux dimensions de
la grille et une installation dans les ressources Unity.

### 10.4 Cohérence des personnages

Les personnages doivent conserver une identité reconnaissable entre
portrait, sprite de jeu et frames d'animation. L'objectif de conception
déjà exprimé est de générer une représentation portrait et une
représentation pixel d'un même personnage avec une graine commune, puis
de relier les fichiers et les métadonnées dans une base persistante.

Cet objectif n'est pas implémenté comme système de base de données dans
le dépôt consulté. Les workflows et scripts présents sont un pipeline de
génération et d'import, pas une base de données de personnages.

### 10.5 Réserves de propriété intellectuelle et licences

Le dépôt indique des sources d'assets CC0 et rappelle que la licence du
checkpoint/LoRA utilisé doit être vérifiée séparément. Certains prompts
historiques du dossier ComfyUI contiennent des références explicites à
des personnages/franchises existants. Ces références sont des données
héritées du pipeline et doivent être auditées avant toute distribution
commerciale ; ce document ne les modifie pas et ne conclut pas à leur
conformité.

## 11. Interface et commandes

### 11.1 Commandes principales relevées

| Action | Clavier | Manette |
|---|---|---|
| Déplacement | ZQSD / flèches (selon mapping du code) | Stick gauche |
| Attaque | J / clic gauche | bouton Ouest (X sur manette Xbox) |
| Technique | K / clic droit | bouton Est (B sur manette Xbox) |
| Saut | Espace | bouton Sud (A sur manette Xbox) |
| Garde | Ctrl gauche | gâchette gauche |
| Course libre (mode linéaire) / course rapide (mode libre) | Maj gauche | épaule gauche |
| Mode de déplacement (libre / linéaire) | F | clic du stick gauche |
| Changer de cible | Tab | épaule droite |
| Overlimit | L | gâchette droite |
| Objet | H | bouton Nord (Y sur manette Xbox) |
| Pause/menu | Échap | Start |
| Interagir (Hub, donjon) | E / Entrée | bouton Sud |

Dans les menus (la lecture se fait par appui, le temps du jeu est arrêté) :

| Action | Clavier | Manette |
|---|---|---|
| Choisir | flèches haut/bas, ou W/S (positions physiques : Z/S en AZERTY) | croix directionnelle |
| Changer de personnage | flèches gauche/droite, ou A/D (Q/D en AZERTY) | croix directionnelle |
| Changer d'onglet (boutique : acheter / vendre) | Q / E, ou page précédente / suivante | épaules |
| Valider | Entrée | bouton Sud |
| Retour / fermer | Échap, ou Retour arrière | bouton Est |

Les indications du HUD et du README ne sont pas toutes formulées de
façon identique. Les mappings effectifs sont ceux de `GameInput.cs` ;
ils devront être testés avec les claviers AZERTY/QWERTY et les manettes
ciblées.

### 11.2 Interfaces existantes dans le code

-   HUD de combat : PV, TP, expérience, alliés (avec niveau), cibles,
    jauges, artes, Overlimit, combo, résultats, message de mode de
    déplacement et annonce des artes et compétences débloqués.
-   Menu de pause : statut, équipement, compétences, objets, système.
-   Interface du Hub : boutique et auberge.
-   Invite d'interaction et étiquettes des PNJ, portails, coffres et
    fontaines.
-   HUD de donjon : mini-carte, messages et fondu entre les salles.

Les interfaces sont dessinées principalement avec `OnGUI` et un kit
d'interface interne (`UiKit`), sans dépendance à un Canvas pour le HUD
décrit. Ce choix, retenu pour sa rapidité, alloue de la mémoire à chaque
image et pourra être revu si l'interface grossit.

## 12. Audio

Aucun système audio de jeu suffisamment documenté n'a été confirmé dans
les fichiers examinés. Musiques, ambiances, bruitages de combat, voix,
options audio et mixage sont donc **à définir / vérifier**.

## 13. Contenu et état de réalisation

| Domaine | État constaté |
|---|---|
| Combat LMBS du héros | Présent dans le code ; déplacement libre par défaut, mode linéaire en option |
| Combo normal en trois coups | Présent dans le code |
| Artes standards et techniques | Présents dans les données et le code (31 artes, évolutions par niveau) |
| TP, garde, garde parfaite, équilibre, stagger | Présents dans le code |
| Overlimit | Présent dans le code |
| IA ennemie et boss à attaque de zone | Présents dans le code |
| Trois rôles d'alliés IA | Présents dans le code ; artes évolutifs selon le niveau |
| Progression, équipement, compétences, inventaire | Modèle et interfaces présents ; compétences au choix |
| Boutique et auberge | Logique UI présente ; Hub généré par outil d'éditeur |
| Sauvegarde JSON | Présente dans `PartyManager` |
| Conquête de monde | Mécanisme présent ; campagne complète non confirmée |
| Donjons multi-salles | Présents (v1) : plan généré, salles à la main, portes, clé, coffres, fontaine, boss, mini-carte ; visuels provisoires |
| Animation pilotée par JSON | Présente |
| Pipeline ComfyUI / import sprites | Présent dans `AssetPack` |
| Villes | Non présentes ; prévues après les donjons |
| Carte du monde | Non présente dans le contenu consulté |
| Refonte graphique 2.5D (tuiles, lumières, ombres) | À faire ; direction décidée |
| Mystic artes branchés à l'Overlimit | Non implémentés (une donnée prévue) |
| Changement de personnage contrôlé | Non confirmé / à développer |
| Base persistante liant portraits et sprites | Non présente dans le dépôt consulté |
| Scénario complet, quêtes, dialogues, fin | À définir |

## 14. Décisions de conception

### 14.1 Décisions prises

1.  Direction graphique : conserver le pixel-art 2.5D et l'enrichir.
2.  Donjons : salles dessinées à la main, assemblées au hasard.
3.  Ordre de travail : donjons, puis villes, puis refonte graphique.
4.  Déplacement en combat : toutes directions par défaut, mode linéaire
    en option.
5.  Progression au choix du joueur (points de compétence, équipement).
6.  Interface en `OnGUI`.

### 14.2 Décisions à valider

1.  Titre définitif et identité de marque.
2.  Scénario, protagoniste, factions et enjeux.
3.  Ton et direction artistique finale (au-delà du pixel-art 2.5D).
4.  Structure de campagne et nombre de mondes.
5.  Sens et conséquences de la conquête.
6.  Composition définitive du groupe et recrutement.
7.  Éventuel contrôle direct des alliés.
8.  Règles définitives des artes mystiques.
9.  Forme des villes et place de la carte du monde.
10. Reprise d'une expédition de donjon après sortie ou mort.
11. Plateformes cibles, durée de jeu et modèle de distribution.
12. Politique audio et accessibilité.
13. Pipeline final de character design et gestion des assets.

## 15. Glossaire

-   **LMBS :** Linear Motion Battle System, combat où les combattants se
    déplacent le long d'une ligne orientée vers une cible. Le jeu
    propose ce mode et un déplacement libre.
-   **Déplacement libre :** mode de combat où le joueur se déplace dans
    toutes les directions en gardant la cible en face.
-   **Arte :** compétence active de combat.
-   **Arte standard :** arte déclenché par l'attaque et une direction.
-   **Arte technique :** arte déclenché par la commande technique et une
    direction, généralement consommateur de TP.
-   **Impulsion (de direction) :** direction poussée moins de 0,25 s
    avant la touche d'attaque, qui déclenche un arte directionnel en
    déplacement libre.
-   **TP :** ressource utilisée pour les artes.
-   **Overlimit :** état temporaire renforçant le héros et supprimant le
    coût en TP.
-   **Poise / équilibre :** jauge déterminant la résistance au stagger.
-   **Stagger :** état de vacillement/interruption.
-   **Gald :** monnaie du jeu.
-   **Salle (modèle de salle) :** salle de donjon dessinée à la main
    (taille, décors, emplacements, sorties) que le générateur assemble.
-   **Graine :** nombre qui détermine un plan de donjon ; la même graine
    redonne le même plan.
-   **Clé du gardien :** objet qui ouvre la porte du boss d'un donjon.
-   **ScriptableObject :** asset Unity contenant des données de jeu
    éditables dans l'éditeur.
-   **AssetPack :** pipeline et bibliothèque de ressources graphiques du
    projet.

## 16. Historique des révisions

| Révision | Date | Contenu |
|---|---|---|
| 0.1 | 26 novembre 2026 | Version initiale, établie sur l'état de la branche `main`. |
| 0.2 | 27 novembre 2026 | Déplacement libre en combat, donjons multi-salles générés, Hub à deux portails, catalogues (31 artes, 27 compétences, 25 objets, 4 personnages, 10 ennemis, 14 salles), commandes de menu, décisions consignées ; tableaux convertis au format Markdown standard. Les fonctions ajoutées dans cette révision n'ont pas encore été exécutées en jeu par l'auteur de la révision. |
