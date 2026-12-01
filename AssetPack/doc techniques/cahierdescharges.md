# CAHIER DES CHARGES

## Le Vilain Isekai --- Game-Unity

> Cahier des charges de référence construit à partir de la conception
> connue et de l'état du dépôt. Il sépare les fonctionnalités déjà
> présentes des objectifs restant à spécifier ou à réaliser. Il ne
> constitue pas une autorisation de modifier le code.

-   **Projet :** Game-Unity
-   **Dépôt :** `Gaetan1303/Game-Unity`
-   **Branche de référence consultée :** `main` (état du 26 novembre 2026)
-   **Code pris en compte (révision 0.2) :** livraisons du 27 novembre 2026
    (déplacement libre en combat, donjons multi-salles, Hub à deux
    portails). Selon ce qui est fusionné dans `main`, ces éléments peuvent
    ne pas y figurer encore.
-   **Date d'état :** 27 novembre 2026 --- révision 0.2
-   **Moteur :** Unity `6000.5.3f1`
-   **Statut :** cahier des charges à valider (révision 0.2)

------------------------------------------------------------------------

## 1. Objet et règles de lecture

Le présent document fixe le périmètre fonctionnel, technique, graphique
et qualitatif du projet.

Chaque exigence possède :

-   un identifiant stable ;
-   une priorité ;
-   un statut de référence ;
-   un critère d'acceptation vérifiable.

### 1.1 Statuts

-   **Présent :** le mécanisme correspondant est identifiable dans le
    code ou les données versionnées.
-   **Partiel :** une partie existe, mais le périmètre complet n'est pas
    démontré.
-   **À faire :** le besoin est annoncé ou retenu comme objectif, mais
    n'est pas présent dans l'état consulté.
-   **À définir :** les règles ou critères ne sont pas assez précis pour
    être acceptés.

Un qualificatif entre parenthèses précise une limite du statut, par
exemple « Présent (v1) » (première version, à enrichir), « Présent
(mécanisme) » (le contenu reste à produire) ou « Présent (non mesuré) »
(mis en place, effet non mesuré).

### 1.2 Priorités

-   **P0 --- Fondamental :** indispensable pour disposer d'une boucle de
    jeu stable.
-   **P1 --- Important :** nécessaire pour compléter l'expérience
    prévue.
-   **P2 --- Évolution :** amélioration ou contenu additionnel après
    validation du socle.

Les priorités proposées sont des recommandations de cadrage, pas une
planification déjà approuvée.

### 1.3 Révisions du document

| Révision | Date | Contenu |
|---|---|---|
| 0.1 | 26 novembre 2026 | Version initiale, établie sur l'état de la branche `main`. |
| 0.2 | 27 novembre 2026 | Mise à jour avec le code livré le 27 novembre : déplacement libre en combat, donjons multi-salles générés, Hub à deux portails, validation des données, tests EditMode étendus. Décisions du propriétaire consignées (§12). Tableaux convertis au format Markdown standard. |

**Lecture des statuts dans la révision 0.2.** « Présent » signifie, comme
dans la révision 0.1, que le mécanisme est identifiable dans le code.
Les fonctions ajoutées dans cette révision (F-007, F-008, §4.8, T-016 à
T-019) sont couvertes par des tests EditMode écrits pour elles. Ni ces
tests ni le jeu n'ont encore été exécutés dans Unity par l'auteur de la
révision : leur recette (§8.2) reste à faire.

## 2. Objectifs du projet

Le jeu doit proposer un Action RPG en sprites 2D avec combats temps réel
de type LMBS (déplacement libre par défaut, mode linéaire classique en
option), un protagoniste vilain réincarné, un groupe d'alliés, une
progression RPG, des expéditions en donjon et une conquête de mondes.

Objectifs :

1.  rendre le combat agréable, lisible et réactif ;
2.  permettre une progression persistante du groupe ;
3.  offrir des rôles d'alliés complémentaires ;
4.  relier les rencontres, les boss et la conquête ;
5.  construire une identité graphique originale et cohérente ;
6.  permettre d'enrichir le contenu sans réécrire les systèmes de
    données ;
7.  proposer des expéditions en donjon variées et rejouables ;
8.  donner aux lieux (villes, donjons) une identité graphique cohérente.

## 3. Périmètre

### 3.1 Inclus dans le périmètre

-   déplacement et combat LMBS (déplacement libre ou linéaire) ;
-   attaques normales et artes ;
-   PV, TP, équilibre, garde, stagger et Overlimit ;
-   ciblage et IA ennemie ;
-   IA des alliés ;
-   progression, équipement, compétences et inventaire ;
-   économie, boutique, auberge ;
-   rencontres, résultats, mondes et portails ;
-   donjons multi-salles générés (salles dessinées à la main, assemblage
    aléatoire), portes verrouillées, clés, coffres et salles de repos ;
-   sauvegarde locale ;
-   animations pilotées par données ;
-   pipeline de génération et d'import des sprites.

### 3.2 Non défini ou hors périmètre validé

-   scénario complet et dialogues ;
-   carte du monde complète ;
-   campagne complète de plusieurs mondes ;
-   villes (plusieurs zones reliées, PNJ, boutiques) --- prévues après
    les donjons, non spécifiées en détail ;
-   mini-boss, pièges, salles secrètes et persistance d'une expédition
    de donjon ;
-   système de quêtes ;
-   contrôle direct d'autres personnages ;
-   système audio final ;
-   plateformes et exigences de distribution ;
-   base de données de personnages pour relier les variantes
    portrait/pixel ;
-   modèle économique ou stratégie de publication.

Ces sujets ne doivent pas être considérés comme livrés.

## 4. Exigences fonctionnelles

### 4.1 Déplacement et commandes

| ID | Exigence | Priorité | Statut | Critère d'acceptation |
|---|---|---|---|---|
| F-001 | Le joueur peut se déplacer dans l'environnement. | P0 | Présent | Le personnage se déplace avec le clavier et le stick gauche. |
| F-002 | En combat, le joueur se déplace dans toutes les directions (déplacement libre, mode par défaut) en gardant sa cible en face. | P0 | Présent | Avec une cible valide, les quatre directions déplacent le joueur dans le plan ; il reste tourné vers la cible ; la cible n'est pas perdue automatiquement. |
| F-003 | Le joueur peut utiliser une course libre / rapide. | P1 | Présent | En mode linéaire, la commande dédiée quitte temporairement la ligne vers la cible ; en mode libre, elle accélère le déplacement. |
| F-007 | Le joueur peut choisir le mode de déplacement en combat (libre ou linéaire). | P1 | Présent | La commande dédiée (F au clavier, clic du stick gauche à la manette) bascule entre les deux modes, affiche un message et mémorise le choix entre les sessions. Le mode linéaire reproduit l'ancien comportement : déplacement sur la ligne héros-cible. |
| F-008 | En mode libre, un arte directionnel se distingue de la marche. | P1 | Présent | Une direction n'est prise pour un arte que si elle a été poussée moins de 0,25 s avant la touche d'attaque ou de technique ; maintenue plus longtemps, la touche donne l'attaque normale ou la technique neutre. En mode linéaire, la direction maintenue suffit. |
| F-004 | Le joueur peut sauter. | P1 | Présent | Une pression de saut au sol déclenche un saut ; une pression en l'air ne crée pas de saut supplémentaire non prévu. |
| F-005 | Le joueur peut changer de cible. | P0 | Présent | La commande cible fait cycler les ennemis valides. |
| F-006 | Les commandes sont accessibles au clavier et à la manette. | P0 | Partiel | Chaque action principale doit être testée sur les deux périphériques et les mappings affichés doivent correspondre au code. |

### 4.2 Combat du joueur

| ID | Exigence | Priorité | Statut | Critère d'acceptation |
|---|---|---|---|---|
| F-010 | Le joueur possède une attaque normale en combo de trois coups. | P0 | Présent | Les pressions successives dans la fenêtre définie produisent les trois coups dans l'ordre. |
| F-011 | Les dégâts d'une attaque sont appliqués au moment synchronisé avec l'animation. | P0 | Présent | L'événement `hit` correspond à l'application des dégâts. |
| F-012 | Les artes standards sont déclenchés par attaque + direction. | P0 | Présent | Les emplacements directionnels valides lancent l'arte associé (en déplacement libre : voir F-008). |
| F-013 | Les artes techniques sont déclenchés par technique + direction. | P0 | Présent | Les emplacements techniques valides lancent l'arte associé (en déplacement libre : voir F-008). |
| F-014 | Les artes vérifient les TP et leur cooldown. | P0 | Présent | Un arte non abordable ou en recharge ne s'exécute pas ; un arte abordable est exécuté. |
| F-015 | Une commande d'arte légèrement anticipée peut être bufferisée. | P1 | Présent | Une commande reçue pendant une indisponibilité courte est exécutée lorsque le personnage devient disponible, si elle n'a pas expiré. |
| F-016 | Une attaque du héros qui touche ouvre une fenêtre d'annulation. | P0 | Présent | Un arte peut être enchaîné dans la fenêtre ; un coup d'allié seul ne l'ouvre pas. |
| F-017 | Un stagger peut interrompre un arte en cours. | P0 | Présent | Si le personnage est interrompu, le lancement et la récupération en cours sont annulés conformément au système. |
| F-018 | Les artes mystiques sont exécutés en Overlimit. | P1 | À faire | Un arte mystique défini et débloqué peut être sélectionné puis lancé pendant l'Overlimit ; son coût, son timing et son résultat sont validés. |
| F-019 | Les éléments des artes gèrent résistances et faiblesses. | P2 | À définir | Une matrice élémentaire validée modifie les dégâts selon les règles approuvées. |

### 4.3 Défense et état des combattants

| ID | Exigence | Priorité | Statut | Critère d'acceptation |
|---|---|---|---|---|
| F-020 | Les combattants possèdent des PV et peuvent mourir. | P0 | Présent | Les dégâts diminuent les PV, et un PV nul déclenche une seule fois l'événement de mort. |
| F-021 | L'équilibre peut être réduit jusqu'au stagger. | P0 | Présent | Une jauge d'équilibre épuisée déclenche un stagger et se réinitialise. |
| F-022 | La garde réduit les dégâts et empêche certains contrôles. | P0 | Présent | Une garde normale applique le multiplicateur configuré et annule stagger/projection/mise à terre. |
| F-023 | La garde parfaite annule un coup dans une fenêtre de timing. | P1 | Présent | Une garde déclenchée dans la fenêtre définie bloque intégralement le coup et déclenche l'événement de garde parfaite. |
| F-024 | La super armure protège temporairement contre les contrôles. | P1 | Présent | Pendant sa durée, les effets de stagger/projection/mise à terre ne s'appliquent pas. |
| F-025 | Le joueur peut activer l'Overlimit lorsque la jauge est pleine. | P1 | Présent | La jauge se remplit selon les règles configurées, l'activation démarre un état temporaire et les bonus cessent à expiration. |

### 4.4 Ennemis, rencontres et récompenses

| ID | Exigence | Priorité | Statut | Critère d'acceptation |
|---|---|---|---|---|
| F-030 | Une rencontre s'active lorsque le joueur entre dans sa zone. | P0 | Présent | Les ennemis dormants deviennent actifs et l'état de combat passe à Battle. |
| F-031 | Les ennemis poursuivent et attaquent une cible valide. | P0 | Présent | L'ennemi sélectionne périodiquement une cible, poursuit dans sa portée d'aggro et attaque à portée. |
| F-032 | Les attaques ennemies possèdent un délai de préparation lisible. | P0 | Présent | Un télégraphe précède les dégâts et le timing est observable. |
| F-033 | Les boss peuvent utiliser une attaque de zone. | P1 | Présent | L'attaque est télégraphiée, applique les dégâts dans la zone et respecte l'interruption prévue. |
| F-034 | La victoire est déclenchée lorsque tous les ennemis d'une rencontre sont morts. | P0 | Présent | L'état Results apparaît et les récompenses sont attribuées une seule fois. |
| F-035 | Les résultats affichent les principales statistiques du combat. | P1 | Présent | L'écran affiche EXP, galds, combo maximal, dégâts, durée et rang. |
| F-036 | Un boss peut déclarer un monde conquis à sa mort. | P1 | Partiel | Le monde référencé est marqué conquis et son état est conservé après une sauvegarde puis un rechargement. Le boss du donjon utilise ce mécanisme ; l'état n'est écrit sur disque qu'à la sauvegarde suivante (fontaine, auberge ou menu), pas à la mort du boss. |
| F-037 | Une campagne complète permet de progresser entre plusieurs mondes. | P1 | À faire | Plusieurs mondes reliés, leurs conditions d'accès et leur progression sont jouables de bout en bout. |
| F-038 | Les donjons peuvent comporter plusieurs salles. | P1 | Présent (v1) | Le joueur traverse plusieurs salles liées avec transitions, rencontres et sortie cohérentes. Détail et critères : §4.8 (F-070 à F-079). |
| F-039 | Une carte du monde permet de choisir une destination. | P1 | À faire | Les destinations accessibles sont visibles et un choix valide charge le monde correspondant. |

### 4.5 Groupe et progression

| ID | Exigence | Priorité | Statut | Critère d'acceptation |
|---|---|---|---|---|
| F-040 | Le groupe peut contenir plusieurs personnages avec des fiches propres. | P0 | Présent | Chaque membre possède un identifiant stable, un niveau, des statistiques et des données de progression. |
| F-041 | Les alliés possèdent des rôles IA distincts. | P0 | Présent | Fighter, Mage et Healer exécutent des comportements adaptés à leur rôle. |
| F-042 | Les alliés peuvent cibler l'ennemi ciblé par le héros. | P1 | Présent | Si la cible du héros est valide, les alliés l'utilisent comme priorité. |
| F-043 | Le groupe reçoit de l'expérience après une victoire. | P0 | Présent | Chaque membre reçoit l'expérience et les bonus applicables. |
| F-044 | Les niveaux augmentent les statistiques et donnent des points de compétence. | P0 | Présent | Les valeurs finales reflètent la croissance et un point de compétence est attribué par niveau gagné. |
| F-045 | Le joueur peut apprendre des compétences selon les prérequis. | P1 | Présent | Niveau, propriétaire, prérequis et coût en points sont vérifiés. |
| F-046 | Le joueur peut réinitialiser ses compétences contre des galds. | P1 | Présent | Les points dépensés sont rendus après paiement du coût. |
| F-047 | Le joueur peut équiper arme, armure et accessoire. | P1 | Présent | Le niveau, le type et le propriétaire sont vérifiés ; l'ancien équipement retourne dans l'inventaire. |
| F-048 | Le joueur peut changer de personnage contrôlé. | P2 | À faire | Le joueur peut prendre le contrôle d'un membre éligible sans perdre son état ni casser l'IA du groupe. |
| F-049 | Le joueur peut consulter les fiches du groupe. | P1 | Présent | Le menu affiche les données de chaque membre et permet de naviguer entre eux. |

### 4.6 Objets et économie

| ID | Exigence | Priorité | Statut | Critère d'acceptation |
|---|---|---|---|---|
| F-050 | Le groupe possède un inventaire persistant. | P0 | Présent | Ajouter, retirer et compter un objet produit des résultats cohérents. |
| F-051 | Le joueur peut utiliser un consommable de soin. | P1 | Présent | L'objet est consommé et les PV sont restaurés selon sa valeur, sans dépasser le maximum. |
| F-052 | Le joueur peut acheter et vendre des objets au marchand. | P1 | Présent | Les galds et quantités changent correctement et un achat non abordable est refusé. |
| F-053 | L'auberge peut soigner le groupe. | P1 | Présent | Le repos débite le coût et restaure les PV des membres présents ainsi que les TP du héros. |
| F-054 | L'auberge et le menu système permettent de sauvegarder. | P0 | Présent | Une sauvegarde réussie écrit les données et le rechargement restaure les données persistantes. |

### 4.7 Menus et interface

| ID | Exigence | Priorité | Statut | Critère d'acceptation |
|---|---|---|---|---|
| F-060 | Le HUD affiche les informations utiles au combat. | P0 | Présent | PV, TP, expérience, jauges, alliés, cible, artes, combo et résultats sont lisibles. |
| F-061 | Le menu pause comporte statut, équipement, compétences, objets et système. | P1 | Présent | Chaque onglet s'ouvre, se navigue et exécute ses actions valides. |
| F-062 | Les menus suspendent le temps du jeu. | P1 | Présent | L'ouverture met le temps de jeu en pause et la fermeture le rétablit. |
| F-063 | Le Hub permet d'interagir avec PNJ et portails. | P1 | Partiel | La scène Hub générée permet d'ouvrir les services (boutique, auberge, fiches) et de voyager vers une destination valide : portail des Catacombes (donjon) et portail de l'Arène d'entraînement. |
| F-064 | Les commandes affichées correspondent aux commandes réellement actives. | P0 | À vérifier | Chaque libellé est testé en clavier AZERTY, QWERTY et manette. Le texte d'aide du HUD a été mis à jour avec la commande de mode de déplacement ; la vérification reste à faire. |

### 4.8 Donjons

| ID | Exigence | Priorité | Statut | Critère d'acceptation |
|---|---|---|---|---|
| F-070 | Un plan de donjon est généré à partir d'une graine, de façon déterministe. | P1 | Présent | La même graine et la même configuration donnent le même plan ; des graines différentes donnent des plans différents. Le plan est connexe, ses portes sont symétriques et aucune case n'est occupée deux fois. |
| F-071 | Les salles sont dessinées à la main et assemblées aléatoirement. | P1 | Présent | Chaque salle est un modèle de données (taille, décors, emplacements d'ennemis, point d'intérêt, sorties possibles). Un modèle n'est tiré que s'il sait porter toutes les portes nécessaires à sa position. |
| F-072 | Les salles de combat verrouillent leurs portes jusqu'à la victoire. | P1 | Présent | La rencontre démarre à l'entrée ; les portes sont verrouillées (marque rouge, message) jusqu'à la mort de tous les ennemis, puis s'ouvrent. |
| F-073 | La porte du boss est verrouillée par une clé trouvable sans la franchir. | P1 | Présent | Le boss occupe une impasse dont l'unique porte est verrouillée des deux côtés ; la clé est dans un coffre d'une salle de trésor accessible depuis le départ ; la porte consomme la clé. |
| F-074 | Les coffres donnent du butin. | P1 | Présent | Un coffre ne s'ouvre qu'une fois et donne des galds, des consommables, parfois un équipement adapté au niveau du héros, et la clé du boss s'il en est le porteur. |
| F-075 | La fontaine d'une salle de repos soigne le groupe et sauvegarde. | P1 | Présent | Une seule utilisation par salle : PV du groupe restaurés, sauvegarde écrite, message de confirmation ou d'échec. |
| F-076 | Une mini-carte montre les salles découvertes. | P1 | Présent | La salle actuelle, les salles visitées (avec leur type), les salles voisines inconnues, les portes verrouillées et la possession de la clé sont visibles. |
| F-077 | Le joueur peut quitter le donjon ; sa mort le ramène au Hub. | P1 | Présent | Une sortie est disponible dans la salle de départ et, après la défaite du boss, dans sa salle ; un game over charge le Hub s'il est configuré, sinon recharge la scène. |
| F-078 | La difficulté augmente avec la profondeur. | P1 | Présent | Les paliers d'ennemis accessibles, leur nombre par salle et leurs PV/dégâts augmentent avec la distance au départ, selon la configuration du donjon. Les valeurs fournies sont un prototype à équilibrer. |
| F-079 | Plusieurs donjons peuvent partager la même scène. | P2 | Présent (mécanisme) | Un monde peut référencer sa propre configuration de donjon ; la scène génère le donjon du monde choisi par le portail. Un seul donjon de contenu (« Les Catacombes ») est fourni. |

Les transitions entre salles utilisent un fondu au noir pendant lequel
les contrôles du jeu sont verrouillés. Les visuels du donjon sont
provisoires (voir G-009).

### 4.9 Villes et lieux

| ID | Exigence | Priorité | Statut | Critère d'acceptation |
|---|---|---|---|---|
| F-080 | Une ville est composée de plusieurs zones reliées. | P1 | À faire | Le joueur se déplace entre plusieurs zones d'une même ville ; chaque zone a son contenu et ses sorties. |
| F-081 | Les villes proposent PNJ, boutiques et services. | P1 | À faire | Les services du Hub actuel (boutique, auberge, fiches) sont réutilisables dans une ville et configurables par zone. |
| F-082 | Les villes sont reliées au reste du monde. | P1 | À définir | La liaison avec le Hub, les donjons et la carte du monde est définie et jouable. |

Ordre de travail décidé par le propriétaire : donjons, puis villes, puis
refonte graphique (§12).

## 5. Exigences techniques

| ID | Exigence | Priorité | Statut | Critère d'acceptation |
|---|---|---|---|---|
| T-001 | Le projet doit s'ouvrir avec Unity 6000.5.3f1. | P0 | Présent | L'éditeur ouvre le projet sans erreur bloquante de version. |
| T-002 | Les entrées sont centralisées. | P0 | Présent | Les scripts gameplay passent par `GameInput` pour les actions du joueur. |
| T-003 | Les données d'artes, compétences, personnages, objets, ennemis, salles, donjons et mondes sont configurables. | P0 | Présent | Les données sont éditables en assets dédiés et consommées par les systèmes correspondants. |
| T-004 | La logique de groupe est isolée des scènes autant que possible. | P0 | Présent | Les opérations métier de `PartyModel` sont testables sans lancer une scène. |
| T-005 | Les données de partie sont sauvegardées localement en JSON. | P0 | Présent | Un cycle sauvegarde/chargement restaure les données du groupe et les mondes conquis. |
| T-006 | Les changements de format de sauvegarde doivent être gérés. | P1 | À faire | Une sauvegarde d'une version antérieure est migrée ou refusée proprement avec message explicite. |
| T-007 | Les scènes utilisées par les portails et le game over doivent être dans les Build Settings. | P0 | Partiel | Chaque destination utilisée se charge en build, et la scène active peut être rechargée après game over. Les outils d'éditeur ajoutent et activent leurs scènes (le Hub en première position) et le portail refuse une destination absente avec un message explicite ; la vérification en build reste à faire. |
| T-008 | Les animations doivent être pilotées par données JSON. | P1 | Présent | Les clips peuvent être modifiés sans modifier le code du lecteur. |
| T-009 | Les événements d'animation doivent synchroniser les actions de combat. | P0 | Présent | Les événements `hit` et `release` correspondent aux impacts/lancements. |
| T-010 | Les ressources graphiques doivent respecter la norme de pixels du projet. | P1 | Présent | Les images importées respectent tailles, PPU, filtrage et pivots attendus. |
| T-011 | Le pipeline ComfyUI doit conserver les workflows existants. | P0 | Présent comme fichiers | Les workflows versionnés restent disponibles et ne sont pas remplacés sans décision explicite. |
| T-012 | Les portraits et sprites d'un personnage doivent partager une identité et une graine commune. | P1 | À faire / à valider | Pour un personnage donné, les sorties portrait et pixel utilisent la graine convenue et sont liées à un même identifiant de personnage. |
| T-013 | Les assets générés doivent être traçables. | P1 | Partiel | Le personnage, workflow, modèle, LoRA, seed, prompts, date et sorties sont enregistrés avec des identifiants stables. |
| T-014 | Les droits des modèles, LoRA et assets doivent être vérifiés avant distribution. | P0 | À faire | Chaque ressource livrée possède une provenance et une licence compatibles avec l'usage visé. |
| T-015 | Le jeu doit fonctionner sans erreur bloquante lors des boucles principales. | P0 | À vérifier | Les parcours exploration → rencontre → victoire → progression → sauvegarde → rechargement passent sans exception bloquante. |
| T-016 | Le générateur de plans de donjon est de la logique pure, testable hors scène. | P1 | Présent | Les invariants du plan (connexité, symétrie des portes, boss en impasse, clé accessible, modèles compatibles) sont vérifiés par des tests EditMode sur des centaines de graines, y compris aux tailles limites. |
| T-017 | Le code est séparé en assemblies Runtime et Tests. | P1 | Présent | `Game.Runtime` contient les scripts de jeu ; `Game.Tests.EditMode` contient les tests ; les scripts d'éditeur restent dans l'assembly d'éditeur par défaut. |
| T-018 | Les données peuvent être validées depuis l'éditeur. | P1 | Présent | Le menu de validation signale ids en double ou vides, paramètres incohérents, prérequis invalides, équipements de départ interdits, salles mal dimensionnées et destinations de portail absentes des Build Settings. |
| T-019 | Les boucles chaudes évitent les allocations inutiles. | P1 | Présent (non mesuré) | Les caches d'animation, le recyclage des effets, la détection de dégâts par registre et la mise en cache de la caméra sont en place ; leur effet n'a pas été mesuré (voir §7.3). |

## 6. Exigences graphiques et animation

### 6.1 Norme technique connue

Les valeurs suivantes sont issues de `AssetPack/SPRITE_STANDARD.md` :

-   PPU 24 pour héros, ennemis, alliés et environnement pixel-art ;
-   résolution de référence 320×180 ;
-   héros 64×64, silhouette debout de 48 px environ ;
-   ennemis et alliés 32×32 ;
-   boss 48×48 ;
-   tuiles 32×32 ;
-   effets 64×64, PPU 64 ;
-   filtrage Point, sans mipmaps ni compression.

**Direction retenue (27 novembre 2026).** Le propriétaire a décidé de
conserver le pixel-art 2.5D actuel et de l'enrichir (tuiles, lumières,
ombres) plutôt que de changer de style. La norme ci-dessus reste la
référence.

### 6.2 Exigences

| ID | Exigence | Priorité | Statut | Critère d'acceptation |
|---|---|---|---|---|
| G-001 | Les personnages doivent conserver une silhouette et une identité cohérentes entre les frames. | P0 | Partiel | Les poses d'un même personnage conservent visage, cheveux, vêtements, proportions et équipement. |
| G-002 | Les frames doivent respecter les guides de pose. | P0 | Partiel | Les membres et l'orientation générale correspondent au guide, sans déformation majeure. |
| G-003 | Les pieds doivent rester alignés sur une baseline cohérente. | P1 | Présent dans le pipeline | Les frames d'une animation ne sautent pas verticalement à cause d'un alignement variable. |
| G-004 | Le fond doit être détouré proprement. | P1 | Présent dans le pipeline | Aucun halo de fond vert n'est visible autour du sprite importé. |
| G-005 | Les sprites doivent respecter la palette et la grille du projet. | P1 | Présent dans le pipeline | Les images finales ont les dimensions et le nombre de couleurs configurés. |
| G-006 | Les animations doivent être fluides et lisibles. | P0 | Partiel | Les cycles ne présentent pas de ruptures de silhouette, de glissement ou de changement d'échelle involontaire. |
| G-007 | Les effets de combat doivent rester lisibles sans masquer l'action. | P1 | À valider | Chaque effet est visible, correctement orienté et ne recouvre pas durablement les acteurs. |
| G-008 | La direction artistique doit être originale et commercialement exploitable. | P0 | À faire / à valider | Les prompts, références, checkpoints, LoRA et sources d'assets sont audités et documentés. |
| G-009 | Les visuels provisoires du donjon sont remplacés par des visuels dédiés. | P1 | À faire | Portes, coffre, fontaine, sortie et décors des salles n'utilisent plus de sprites réemployés ou de rectangles colorés ; ils respectent la norme de pixels. |
| G-010 | La refonte graphique enrichit le rendu pixel-art 2.5D. | P1 | À faire | Tuiles de sol et de mur variées, éclairage, ombres et ambiance par type de salle sont en place sans casser la norme PPU 24 / 320×180 ni la lisibilité du combat. |
| G-011 | La caméra est bornée à la salle courante. | P2 | À faire | La caméra ne montre pas l'extérieur de la salle aux bords des salles de donjon. |

### 6.3 Pipeline à préserver

Le dépôt contient plusieurs workflows ComfyUI et outils Python. Le
périmètre du présent cahier des charges est de préserver les workflows
existants et d'améliorer leur utilisation sans les remplacer
arbitrairement.

Le pipeline doit pouvoir : 1. charger une référence de personnage ; 2.
générer des vues/poses cohérentes ; 3. conserver la graine prévue pour
la cohérence ; 4. convertir les images vers les dimensions du jeu ; 5.
contrôler le détourage, l'alpha, la palette et la baseline ; 6.
installer les sprites dans les ressources Unity ; 7. conserver les
métadonnées et la provenance des générations.

La base persistante reliant les portraits, sprites et données de
personnage est un objectif distinct du pipeline de génération actuel.

## 7. Exigences de qualité

### 7.1 Fiabilité

-   Une rencontre ne doit attribuer ses récompenses qu'une fois.
-   Une mort ne doit déclencher ses effets qu'une fois.
-   Un achat ou une vente doit maintenir la cohérence entre monnaie et
    inventaire.
-   Une sauvegarde corrompue doit être détectée et traitée sans crash
    non contrôlé.
-   Une scène absente des Build Settings doit produire une erreur
    explicite, pas un échec silencieux.

### 7.2 Lisibilité et ergonomie

-   Les télégraphes de boss doivent être visibles avant les attaques.
-   Les fenêtres de combo et de buffer doivent être cohérentes avec les
    animations.
-   Les menus doivent être utilisables au clavier et à la manette.
-   Les commandes visibles à l'écran doivent correspondre aux mappings
    actifs.
-   Les états de cooldown, de TP insuffisants et d'indisponibilité
    doivent être compréhensibles.

### 7.3 Performance

Les seuils chiffrés de FPS, mémoire, temps de chargement et plateformes
ne sont pas définis. Ils doivent être fixés après choix des plateformes
cibles.

Critères minimaux à établir :

-   framerate cible ;
-   nombre maximal d'acteurs simultanés ;
-   coût des effets et projectiles ;
-   mémoire maximale ;
-   temps de chargement entre scènes ;
-   résolution et ratios d'écran supportés.

Mesures de prévention déjà en place (non chiffrées, voir T-019) : caches
des sprites et des teintes d'animation, recyclage des effets visuels,
détection de dégâts par parcours du registre des combattants au lieu de
requêtes physiques, caméra mise en cache. L'interface en `OnGUI` alloue
de la mémoire à chaque image ; elle est acceptable pour un prototype
mais à reconsidérer si l'interface grossit.

## 8. Tests et validation

### 8.1 Tests automatisés existants

Le dépôt contient 88 tests EditMode répartis sur huit fichiers :

| Fichier | Tests | Domaine |
|---|---|---|
| `AnimPlayerTests` | 9 | lecteur d'animation, évènements, boucles, teintes |
| `ArteDatabaseTests` | 14 | base d'artes, évolutions, équipement automatique, validation |
| `ArteIntentTests` | 3 | impulsion de direction en déplacement libre |
| `CatalogDatabaseTests` | 7 | bases de personnages et d'objets, boutique |
| `DungeonGeneratorTests` | 16 | plans de donjon, choix des modèles, ennemis, validation |
| `HealthTests` | 9 | dégâts, garde, garde parfaite, armure, équilibre, soin |
| `PartyModelTests` | 21 | statistiques, équipement, compétences, expérience, inventaire, sauvegarde JSON |
| `SkillDatabaseTests` | 9 | bonus, filtres, prérequis, validation |

Ces tests sont écrits mais n'ont pas été exécutés par l'auteur de la
révision 0.2 : le Test Runner d'Unity doit être lancé (AT-012). Le
générateur de plans a en outre été vérifié hors Unity, par un portage
fidèle de son algorithme, sur 21 000 plans (7 configurations x 3 000
graines).

### 8.2 Parcours d'acceptation prioritaires

**AT-001 --- Démarrage**

-   Ouvrir le projet dans Unity 6000.5.3f1.
-   Vérifier les packages.
-   Lancer la scène de test configurée.
-   Résultat attendu : aucun blocage de compilation ni référence
    critique manquante.

**AT-002 --- Combat de base**

-   Approcher une rencontre.
-   Verrouiller une cible.
-   Effectuer un combo normal.
-   Résultat attendu : les coups touchent, le combo est comptabilisé et
    l'ennemi réagit.

**AT-003 --- Artes**

-   Utiliser un arte standard puis un arte technique.
-   Vérifier coût TP, cooldown, effet et animation.
-   Tenter un arte sans TP.
-   Résultat attendu : l'arte non abordable ne s'exécute pas.

**AT-004 --- Défense**

-   Subir un coup sans garde, avec garde normale puis garde parfaite.
-   Résultat attendu : réduction/annulation des dégâts et effets de
    contrôle conformes aux règles.

**AT-005 --- Groupe**

-   Vérifier les comportements Fighter, Mage et Healer.
-   Résultat attendu : les alliés se déplacent, ciblent, attaquent et
    soignent selon leur rôle (la soigneuse soigne même sans ennemi
    ciblé).

**AT-006 --- Victoire et progression**

-   Éliminer tous les ennemis d'une rencontre.
-   Résultat attendu : écran de résultats, EXP, galds, progression et
    rang cohérents ; tout le groupe reçoit l'expérience.

**AT-007 --- Inventaire et équipement**

-   Acheter ou récupérer un objet, l'équiper, remplacer l'ancien.
-   Résultat attendu : inventaire et statistiques restent cohérents.

**AT-008 --- Sauvegarde**

-   Sauvegarder, fermer/recharger la partie.
-   Résultat attendu : membres, niveaux, EXP, compétences, équipement,
    inventaire, galds et mondes conquis sont restaurés.

**AT-009 --- Hub et portails**

-   Générer/ouvrir le Hub avec l'outil d'éditeur.
-   Utiliser boutique, auberge, menu groupe et les deux portails
    (Catacombes, Arène).
-   Résultat attendu : chaque action s'ouvre et la destination se charge
    si elle est configurée dans les Build Settings ; une destination
    invalide produit un message explicite.

**AT-010 --- Animation**

-   Exécuter idle, marche, course, saut, attaques et artes.
-   Résultat attendu : pas de frame manquante bloquante, baseline
    cohérente et événements de dégâts synchronisés.

**AT-011 --- Pipeline graphique**

-   Générer une frame via le workflow existant, l'ingérer et
    l'installer.
-   Résultat attendu : dimensions, alpha, palette et rendu Unity
    conformes à la norme.

**AT-012 --- Régression**

-   Exécuter tous les tests EditMode.
-   Résultat attendu : aucun test en échec ; les éventuelles exclusions
    sont documentées.

**AT-013 --- Donjon**

-   Entrer dans le donjon par le portail du Hub.
-   Traverser des salles de combat (portes verrouillées puis
    déverrouillées), ouvrir un coffre, trouver la clé, utiliser la
    fontaine.
-   Franchir la porte du boss avec la clé, vaincre le boss, utiliser le
    portail de sortie.
-   Mourir dans une salle lors d'un second essai.
-   Résultat attendu : transitions sans blocage ni perte de groupe, mini-
    carte cohérente, butin crédité une seule fois, monde conquis, retour
    au Hub en sortie comme en cas de mort, nouveau plan à l'entrée
    suivante.

**AT-014 --- Déplacement libre**

-   En combat avec une cible, se déplacer dans les huit directions ;
    vérifier que la cible reste en face.
-   Basculer en mode linéaire (F), vérifier l'ancien comportement et la
    course libre ; quitter et relancer le jeu : le choix est mémorisé.
-   En mode libre, marcher vers le haut puis appuyer sur la touche
    d'attaque : attaque normale ; pousser la direction puis appuyer dans
    les 0,25 s : arte directionnel.
-   Résultat attendu : conforme à F-002, F-003, F-007 et F-008.

## 9. État initial et écarts à traiter

| Sujet | État observé | Écart / action de cadrage |
|---|---|---|
| README | En retard sur le code | Ne pas l'utiliser comme inventaire fiable des fonctions livrées. |
| Sauvegarde | `PartyManager` écrit `save.json` (groupe, inventaire, galds, mondes conquis) | Ajouter tests de migration et de corruption (T-006). La conquête n'est écrite qu'à la sauvegarde suivante. |
| Menus | GameMenu et HubUI existent | Vérifier en runtime les parcours complets. |
| Hub | Généré par `GameSetupMenu`, deux portails (Catacombes, Arène) | Décider si les scènes générées doivent être versionnées et vérifier les Build Settings en build. |
| Catacombes | `WorldData` : la scène `Dungeon` et la configuration de donjon sont renseignées par les outils d'éditeur | Relancer les menus 3 et 4 si l'asset versionné est ancien (scène vide). |
| Donjon | Présent (v1) : plan généré, salles, portes, clé, coffres, fontaine, boss, mini-carte | Persistance d'expédition, mini-boss, pièges, secrets, variété de contenu, équilibrage et visuels définitifs à traiter. |
| Visuels du donjon | Provisoires (décors de l'arène, sprites teintés, portes en rectangles colorés) | Refonte graphique (G-009, G-010). |
| Caméra de donjon | Suit le héros sans être bornée à la salle | Borner la caméra (G-011). |
| Villes | Non présentes | Concevoir et réaliser (F-080 à F-082). |
| Carte du monde | Non présente | Concevoir et réaliser. |
| Mystic artes | Une donnée prévue (« Néant absolu »), exclue de l'équipement automatique, non branchée | Définir sélection, conditions et exécution. |
| Contrôle d'un allié | Non présent/confirmé | Décider si cela fait partie du jeu cible. |
| Base de données character design | Non identifiée | Définir le modèle persistant qui relie personnage, portrait, sprite, seed et provenance. |
| Référence de personnage | Chemin configuré mais fichier absent de l'arborescence consultée | Fournir ou corriger la référence avant exécution du pipeline. |
| Licences ComfyUI | Checkpoint/LoRA référencés dans les configurations | Vérifier leur licence et auditer les prompts historiques. |
| Audio | Non documenté | Définir les besoins et le pipeline. |

## 10. Découpage de réalisation proposé

Ce découpage est une proposition d'ordre de validation, pas une
estimation calendaire.

### Lot A --- Stabiliser le prototype existant (P0)

-   confirmer la scène de démarrage (les outils placent le Hub en
    première position du Build Settings) ;
-   vérifier les scènes dans Build Settings ;
-   exécuter les tests EditMode (88 tests écrits, jamais exécutés par
    l'auteur de la révision 0.2) ;
-   valider les parcours combat, victoire, progression et sauvegarde ;
-   vérifier les mappings clavier/manette, dont le mode de
    déplacement ;
-   relever les erreurs de ressources et de références.

**Critère de sortie :** une boucle de jeu complète est jouable et
répétable sans erreur bloquante.

### Lot B --- Compléter les systèmes de combat (P1)

-   valider l'équilibrage des artes, du combo et du déplacement libre ;
-   définir les artes mystiques ;
-   compléter la variété des ennemis et boss ;
-   vérifier les interruptions et les timings d'animation.

**Critère de sortie :** les systèmes de combat sont documentés,
équilibrés et testés.

### Lot C --- Compléter le parcours de conquête (P1)

Ordre de travail décidé : donjons, puis villes, puis refonte graphique.

-   [x] donjons multi-salles (v1 présente : F-070 à F-079) ;
-   [ ] équilibrer et enrichir les donjons (mini-boss, pièges, secrets,
    persistance d'expédition) ;
-   [ ] villes : zones reliées, PNJ, boutiques (F-080 à F-082) ;
-   [ ] décider du Hub livré, définir les mondes et destinations ;
-   [ ] créer la carte du monde ;
-   [ ] définir les conditions et conséquences de conquête.

**Critère de sortie :** un parcours de progression entre plusieurs
mondes est jouable.

### Lot D --- Consolider personnages et direction artistique (P0/P1)

-   refonte graphique 2.5D pixel-art : tuiles, lumières, ombres,
    remplacement des visuels provisoires (G-009, G-010, G-011) ;
-   figer les fiches canoniques des personnages ;
-   préserver les workflows ComfyUI existants ;
-   stabiliser identité, poses et animations ;
-   relier portrait et sprites par identifiant et graine ;
-   définir le stockage persistant des métadonnées ;
-   auditer licences et références.

**Critère de sortie :** un personnage peut être généré, contrôlé,
importé et retrouvé avec ses métadonnées, sans perte d'identité
visuelle, et les lieux du jeu partagent une identité graphique
cohérente.

### Lot E --- Préparer la distribution (P1/P2)

-   fixer plateformes et performances cibles ;
-   finaliser audio, accessibilité et options ;
-   tester sauvegardes et chargements en build ;
-   vérifier licences, crédits et provenance ;
-   réaliser une recette complète.

**Critère de sortie :** build distribuable, stable et conforme au
périmètre validé.

## 11. Livrables attendus

-   projet Unity exécutable ;
-   scènes de jeu configurées et versionnées selon décision ;
-   données ScriptableObject validées ;
-   workflows ComfyUI existants préservés ;
-   sprites et animations aux normes ;
-   tests EditMode ;
-   sauvegarde locale testée ;
-   GDD, SDD et cahier des charges maintenus à jour ;
-   crédits et registre des licences des ressources.

## 12. Décisions du propriétaire du projet

### 12.1 Décisions prises

| N° | Décision | Consignée le | Conséquence |
|---|---|---|---|
| D1 | Direction graphique : conserver le pixel-art 2.5D et l'enrichir (tuiles, lumières, ombres). | 27 novembre 2026 | G-010 ; la norme de pixels (§6.1) reste la référence. |
| D2 | Construction des donjons : salles dessinées à la main, assemblées au hasard. | 27 novembre 2026 | F-070, F-071. |
| D3 | Ordre de travail : donjons, puis villes, puis refonte graphique. | 27 novembre 2026 | Lots C et D (§10). |
| D4 | Déplacement en combat : toutes directions (« à la Tales of »), mode linéaire conservé en option. | 27 novembre 2026 | F-002, F-007, F-008. |
| D5 | Interface en `OnGUI` (rapide, comme l'existant) pour menus et Hub. | 27 novembre 2026 | Voir §7.3 pour la réserve de performance. |
| D6 | Progression du groupe au choix du joueur (points de compétence, équipement). | 27 novembre 2026 | F-044 à F-047. |

### 12.2 Points restant à décider

1.  Titre définitif et scénario complet.
2.  Plateformes cibles.
3.  Périmètre exact de la campagne et nombre de mondes.
4.  Contrôle direct des alliés ou non.
5.  Définition des artes mystiques.
6.  Modèle de données persistant des personnages graphiques.
7.  Références visuelles canoniques et licences des checkpoints/LoRA.
8.  Politique audio.
9.  Niveau de finition et critères de performance.
10. Décision de versionner ou non les scènes générées par les outils
    d'éditeur (Hub, Dungeon, TestArena).
11. Forme des villes : nombre de zones, services, lien avec la carte du
    monde.
12. Persistance d'une expédition de donjon (reprise après quitter ou
    mort) : oui ou non.

------------------------------------------------------------------------

## Annexe A --- Références de fichiers du dépôt

### Gameplay et combat

-   `Assets/_Project/Scripts/Player/PlayerController.cs`
-   `Assets/_Project/Scripts/Player/ArteCaster.cs`
-   `Assets/_Project/Scripts/Player/PlayerStats.cs`
-   `Assets/_Project/Scripts/Player/TargetSelector.cs`
-   `Assets/_Project/Scripts/Combat/Health.cs`
-   `Assets/_Project/Scripts/Combat/ArteData.cs`
-   `Assets/_Project/Scripts/Combat/ArteExecutor.cs`
-   `Assets/_Project/Scripts/Combat/ComboTracker.cs`
-   `Assets/_Project/Scripts/Enemies/EnemyAI.cs`
-   `Assets/_Project/Scripts/Allies/AllyAI.cs`

### Progression et monde

-   `Assets/_Project/Scripts/Party/PartyModel.cs`
-   `Assets/_Project/Scripts/Party/PartyManager.cs`
-   `Assets/_Project/Scripts/Party/PartyData.cs`
-   `Assets/_Project/Scripts/World/BattleManager.cs`
-   `Assets/_Project/Scripts/World/EncounterZone.cs`
-   `Assets/_Project/Scripts/World/WorldData.cs`
-   `Assets/_Project/Scripts/World/PortalTravel.cs`

-   `Assets/_Project/Scripts/Dungeon/DungeonLayout.cs`
-   `Assets/_Project/Scripts/Dungeon/DungeonController.cs`
-   `Assets/_Project/Scripts/Dungeon/DungeonHud.cs`
-   `Assets/_Project/Scripts/Dungeon/DungeonConfig.cs`
-   `Assets/_Project/Scripts/Dungeon/RoomTemplate.cs`
-   `Assets/_Project/Scripts/Dungeon/EnemyData.cs`
-   `Assets/_Project/Scripts/Dungeon/EnemyFactory.cs`
-   `Assets/_Project/Scripts/World/HubController.cs`
-   `Assets/_Project/Scripts/World/HubInteractable.cs`

### Interface, animation et outils

-   `Assets/_Project/Scripts/UI/GameMenu.cs`
-   `Assets/_Project/Scripts/UI/HubUI.cs`
-   `Assets/_Project/Scripts/UI/Hud.cs`
-   `Assets/_Project/Scripts/Animation/AnimData.cs`
-   `Assets/_Project/Scripts/Animation/AnimLibrary.cs`
-   `Assets/_Project/Scripts/Animation/AnimPlayer.cs`
-   `Assets/_Project/Editor/GameSetupMenu.cs`
-   `Assets/_Project/Editor/LibraryCatalog.cs`
-   `AssetPack/README.md`
-   `AssetPack/SPRITE_STANDARD.md`
-   `AssetPack/tools/run_pose.py`
-   `AssetPack/tools/ingest.py`

-   `Assets/_Project/Editor/DungeonCatalog.cs`
-   `Assets/_Project/Tests/EditMode/` (8 fichiers de tests)
-   `Assets/_Project/Scripts/Game.Runtime.asmdef`
