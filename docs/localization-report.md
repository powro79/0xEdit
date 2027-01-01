# 0xEdit · Rapport final de localisation

**Bilan du 1er janvier 2027 · révision de travail après v1.6.0 · `unreleased`.** Les 53 localisations de 47 langues, dont les 24 langues officielles de l’Union européenne, sont présentes dans l’application Windows. Les tests locaux n’ont révélé aucun blocage résiduel. Cette révision reste une proposition de publication. Les travaux, ressources et contrôles sont indépendants de tout autre dépôt.

## Couverture des textes

| Contenu | en-US | 52 autres localisations | Ensemble | Valeurs retouchées en seconde passe |
| --- | ---: | ---: | ---: | ---: |
| Interface et messages | 222 | 11 604 | 11 826 | 576 |
| Titres, descriptions de paquet et paragraphes des guides | 8 | 416 | 424 | 196 |
| Fiches, site, légendes, notes et confidentialité | 43 | 2 151 | 2 194 | 367 |
| **Total** | **273** | **14 171** | **14 444** | **1 139** |

Les 219 clés logiques par catalogue donnent **11 607 couples clé-localisation sur 11 607 attendus**. Trois clés de comptage nécessitent des formes grammaticales distinctes. Les 11 826 valeurs incluent ces formes et les libellés accessibles. Les 53 guides comprennent huit blocs chacun. Les 2 194 champs de publication incluent 424 résumés, soit sept versions historiques et la mise à jour en préparation par localisation.

Les catalogues, guides et fiches structurées sont nouveaux par rapport à la base Git locale `2cad61d`. Certains textes existants ont été repris. Le total compte des entrées renseignées, y compris les variantes régionales identiques. Les 1 139 retouches sont incluses dans ce total et proviennent du [relevé de la seconde passe](../localization/linguistic-review.md). Parmi elles, 12 concernent la référence et 1 127 les autres localisations. Aucune traduction supplémentaire n’a été nécessaire en phase 9.

## Résultats et périmètre

| Contrôle | Statut | Constat |
| --- | --- | --- |
| Référence, variables, pluriels, alias, repli et ressources embarquées | **Réussi** | 53 catalogues complets et 842 liens locaux vérifiés. Aucune erreur bloquante. Trois avertissements de correspondance Store. |
| Seconde relecture IA | **Réussi** | 53 localisations relues séparément de la rédaction. Corrections de terminologie, de sens, d’accords, d’avertissements et de textes longs. |
| Suivi incrémental | **Réussi** | 14 363 décisions sur 53 localisations. Aucune en attente pour la version contrôlée. Les formes plurielles, les mots-clés et les dépendances des images ont des unités de suivi propres. |
| Détection de secrets | **Réussi dans le périmètre analysé** | Aucun nom de fichier sensible ni motif courant de clé, de jeton ou de mot de passe repéré parmi les 557 fichiers candidats au versionnement. Le contrôle du contenu porte sur 242 fichiers texte. Les binaires ne sont pas analysés par cette recherche. |
| Tests de base et interface | **Réussi** | 18 tests de base et 7 tests d’interface, dont fichiers de plus de 4 Gio, sélections, annulation, recherche, comparaison, profils et changement de langue. |
| Affichage et parcours | **Réussi** | 54 parcours par échelle, avec une pseudo-localisation allongée. 1 188 captures. Bureau 1 920 × 1 200 à 125 % et simulation Windows 1 536 × 960 à 100 %. Plusieurs dimensions de fenêtre et cinq largeurs du guide. |
| Médias | **Réussi** | 318 emplacements, six par localisation, sur 307 PNG distincts. Aucune différence avec le nouveau rendu à 125 %. L’ordre propre à en-US est conservé. |
| Paquet x64 de test et commande de l’Explorateur | **Réussi** | Hôte COM isolé et paquet local non signé avec 53 langues. Ce paquet sert uniquement aux essais. |
| GitHub Releases | **Réussi en local** | 53 résumés et un corps Markdown par version. La lecture publique de v1.6.0 en phase 8 concordait avec l’archive pour le tag, le titre, le corps et le nom du fichier. Aucun nouveau tag créé. |
| Site web | **Réussi en local** | 53 fiches, guides, coordonnées, ressources, liens publics et projets de notices. Le site redirige vers GitHub. Aucun service de publication web autonome identifié. |
| Microsoft Store | **Réussi pour 50 codes** | 50 fiches manuelles exportées sur 53 sources. Les trois exceptions sont détaillées ci-dessous. Tests CSV sur données synthétiques, sans import réel. |
| État actuel du Store et import sur le compte | **Non réalisé** | Aucun accès authentifié utilisé pour confirmer les fiches en ligne. L’archive 1.5.0 ne couvre que quatre fiches texte. |
| Validation humaine, juridique, certification et publication de la mise à jour | **Non réalisées** | Aucune autorisation de publication déduite des résultats techniques. |
| Apple App Store, Google Play et services de notification externes | **Sans objet** | Aucun canal de ce type identifié pour cette application Windows. |
| Échecs résiduels | **Aucun constaté** | Aucun cas en échec dans les suites locales terminées. Les contrôles non réalisés restent ouverts. |

### Maintenance de la prochaine version

Une modification de la référence produit une liste des clés, langues et destinations à revoir. Les tests isolent les ajouts, suppressions, changements de pluriel, menus cités dans les notices, images partagées et notes de version. Une correction locale ne réécrit aucun autre texte. La validation technique vérifie aussi les ressources embarquées. Une décision explicite après relecture retire les seules entrées sélectionnées. Un reliquat bloque la validation et la préparation des fiches. Cette file ne détecte pas un changement de sens dû au seul code de l’application.

### Défauts corrigés et limites

- Les textes espagnols de recherche évitent le bouton de fermeture. Les sélecteurs roumain et télougou s’adaptent à la barre de défilement. Le pied de comparaison en tamoul et la barre d’état gèrent les textes longs.
- Les guides évitent les coupures de raccourcis en pleine séquence. Les essais en arabe, persan, ourdou et pendjabi shahmukhi vérifient les contenus mixtes, l’ordre des octets et les valeurs techniques. Le contrôle des glyphes Windows et l’examen d’un échantillon ne garantissent pas la justesse visuelle de chaque ligature.
- Le lecteur CSV conserve les paragraphes, les colonnes hors sélection et les métadonnées. Le générateur distingue l’historique GitHub du brouillon non numéroté sous Windows PowerShell 5.1 et PowerShell 7. En phase 8, le navigateur local a vérifié 212 vues, 618 affichages d’images et 158 liens de l’aperçu.
- Les tests utilisent des fenêtres hors écran et des profils temporaires. Pas de second moniteur physique, de validation matérielle à chaque échelle ni de test d’installation sur toutes les versions de Windows. Pour `tl`, le format numérique de test est `fr-BE` car le système a renvoyé une culture invariante. Ce choix ne crée aucune correspondance avec le filipino.
- Le comparatif historique signale **neuf différences de texte** face au Store 1.5.0. Les descriptions et notes changent en anglais américain, allemand, français et néerlandais. Une fonctionnalité change aussi en allemand. Les 46 autres codes admissibles n’ont pas de référence dans cette archive. Les images du Store en ligne restent à examiner.
- Les ressources et le registre de relecture restent dans la copie locale de 0xEdit. La synchronisation de cette révision vers GitHub, la mise à jour des fiches en ligne et la publication sont hors de cette exécution. Aucun service de traduction externe utilisé.

## Suivi par localisation et par plateforme

**OK** indique un contrôle local réussi. **NR** signale un contrôle non réalisé ou une correspondance non confirmée. **SO** signifie sans objet. Un échec serait marqué **Échec**. Chaque code ouvre sa fiche source. Les valeurs UI incluent les pluriels. « Champs » compte les valeurs de publication et « Retouches » les modifications de la seconde passe sur les trois familles de textes. Les deux colonnes d’échelle concernent les parcours visuels et fonctionnels. GitHub, Web et Store décrivent les sorties locales.

| Code | Langue | Valeurs UI | Champs | Retouches | 125 % | 100 % simulé | GitHub | Web | Microsoft Store |
| --- | --- | ---: | ---: | ---: | --- | --- | --- | --- | --- |
| [ar](../store/locales/ar.json) | Arabe | 234 | 41 | 18 | OK | OK | OK | OK | OK · ar |
| [bg](../store/locales/bg.json) | Bulgare | 222 | 41 | 17 | OK | OK | OK | OK | OK · bg |
| [bn](../store/locales/bn.json) | Bengali | 222 | 41 | 18 | OK | OK | OK | OK | OK · bn |
| [cs](../store/locales/cs.json) | Tchèque | 225 | 41 | 15 | OK | OK | OK | OK | OK · cs |
| [da](../store/locales/da.json) | Danois | 222 | 41 | 16 | OK | OK | OK | OK | OK · da |
| [de](../store/locales/de.json) | Allemand | 222 | 43 | 15 | OK | OK | OK | OK | OK · de-DE |
| [el](../store/locales/el.json) | Grec | 222 | 41 | 18 | OK | OK | OK | OK | OK · el |
| [en-GB](../store/locales/en-GB.json) | Anglais britannique | 222 | 43 | 12 | OK | OK | OK | OK | OK · en-GB |
| [en-US](../store/locales/en-US.json) | Anglais américain | 222 | 43 | 12 | OK | OK | OK | OK | OK · en-US |
| [es-419](../store/locales/es-419.json) | Espagnol d’Amérique latine | 225 | 42 | 14 | OK | OK | OK | OK | OK · es-419 |
| [es-ES](../store/locales/es-ES.json) | Espagnol d’Espagne | 225 | 42 | 15 | OK | OK | OK | OK | OK · es-ES |
| [et](../store/locales/et.json) | Estonien | 222 | 41 | 21 | OK | OK | OK | OK | OK · et |
| [fa](../store/locales/fa.json) | Persan | 222 | 41 | 54 | OK | OK | OK | OK | OK · fa |
| [fi](../store/locales/fi.json) | Finnois | 222 | 41 | 19 | OK | OK | OK | OK | OK · fi |
| [fr](../store/locales/fr.json) | Français | 225 | 43 | 16 | OK | OK | OK | OK | OK · fr-FR |
| [ga](../store/locales/ga.json) | Irlandais | 231 | 41 | 22 | OK | OK | OK | OK | OK · ga |
| [ha](../store/locales/ha.json) | Haoussa | 222 | 41 | 63 | OK | OK | OK | OK | OK · ha |
| [hi](../store/locales/hi.json) | Hindi | 222 | 41 | 18 | OK | OK | OK | OK | OK · hi |
| [hr](../store/locales/hr.json) | Croate | 225 | 41 | 15 | OK | OK | OK | OK | OK · hr |
| [hu](../store/locales/hu.json) | Hongrois | 222 | 41 | 21 | OK | OK | OK | OK | OK · hu |
| [id](../store/locales/id.json) | Indonésien | 219 | 41 | 20 | OK | OK | OK | OK | OK · id |
| [it](../store/locales/it.json) | Italien | 225 | 42 | 28 | OK | OK | OK | OK | OK · it |
| [ja](../store/locales/ja.json) | Japonais | 219 | 42 | 14 | OK | OK | OK | OK | OK · ja |
| [ko](../store/locales/ko.json) | Coréen | 219 | 42 | 19 | OK | OK | OK | OK | OK · ko |
| [lt](../store/locales/lt.json) | Lituanien | 225 | 41 | 11 | OK | OK | OK | OK | OK · lt |
| [lv](../store/locales/lv.json) | Letton | 225 | 41 | 26 | OK | OK | OK | OK | OK · lv |
| [mr](../store/locales/mr.json) | Marathi | 222 | 41 | 26 | OK | OK | OK | OK | OK · mr |
| [mt](../store/locales/mt.json) | Maltais | 231 | 41 | 18 | OK | OK | OK | OK | OK · mt |
| [my](../store/locales/my.json) | Birman | 219 | 41 | 33 | OK | OK | OK | OK | SO |
| [nl](../store/locales/nl.json) | Néerlandais | 222 | 43 | 15 | OK | OK | OK | OK | OK · nl-NL |
| [pa-Arab](../store/locales/pa-Arab.json) | Pendjabi shahmukhi | 222 | 41 | 31 | OK | OK | OK | OK | OK · pa-Arab |
| [pa-Guru](../store/locales/pa-Guru.json) | Pendjabi gurmukhi | 222 | 41 | 32 | OK | OK | OK | OK | NR · pa-IN |
| [pl](../store/locales/pl.json) | Polonais | 225 | 41 | 14 | OK | OK | OK | OK | OK · pl |
| [pt-BR](../store/locales/pt-BR.json) | Portugais du Brésil | 225 | 42 | 15 | OK | OK | OK | OK | OK · pt-BR |
| [pt-PT](../store/locales/pt-PT.json) | Portugais du Portugal | 225 | 42 | 20 | OK | OK | OK | OK | OK · pt-PT |
| [ro](../store/locales/ro.json) | Roumain | 225 | 41 | 47 | OK | OK | OK | OK | OK · ro |
| [ru](../store/locales/ru.json) | Russe | 225 | 42 | 17 | OK | OK | OK | OK | OK · ru |
| [sk](../store/locales/sk.json) | Slovaque | 225 | 41 | 16 | OK | OK | OK | OK | OK · sk |
| [sl](../store/locales/sl.json) | Slovène | 228 | 41 | 14 | OK | OK | OK | OK | OK · sl |
| [sv](../store/locales/sv.json) | Suédois | 222 | 41 | 14 | OK | OK | OK | OK | OK · sv |
| [sw](../store/locales/sw.json) | Swahili | 222 | 41 | 28 | OK | OK | OK | OK | OK · sw |
| [ta](../store/locales/ta.json) | Tamoul | 222 | 41 | 25 | OK | OK | OK | OK | OK · ta |
| [te](../store/locales/te.json) | Télougou | 222 | 41 | 20 | OK | OK | OK | OK | OK · te |
| [th](../store/locales/th.json) | Thaï | 219 | 41 | 17 | OK | OK | OK | OK | OK · th |
| [tl](../store/locales/tl.json) | Tagalog | 222 | 41 | 21 | OK | OK | OK | OK | NR · fil-PH |
| [tr](../store/locales/tr.json) | Turc | 222 | 41 | 17 | OK | OK | OK | OK | OK · tr |
| [uk](../store/locales/uk.json) | Ukrainien | 225 | 41 | 17 | OK | OK | OK | OK | OK · uk |
| [ur](../store/locales/ur.json) | Ourdou | 222 | 41 | 25 | OK | OK | OK | OK | OK · ur |
| [uz-Cyrl](../store/locales/uz-Cyrl.json) | Ouzbek cyrillique | 222 | 41 | 27 | OK | OK | OK | OK | OK · uz-Cyrl |
| [uz-Latn](../store/locales/uz-Latn.json) | Ouzbek latin | 222 | 41 | 41 | OK | OK | OK | OK | OK · uz-Latn |
| [vi](../store/locales/vi.json) | Vietnamien | 222 | 42 | 16 | OK | OK | OK | OK | OK · vi |
| [zh-Hans](../store/locales/zh-Hans.json) | Chinois simplifié | 219 | 42 | 18 | OK | OK | OK | OK | OK · zh-Hans |
| [zh-Hant](../store/locales/zh-Hant.json) | Chinois traditionnel | 219 | 42 | 18 | OK | OK | OK | OK | OK · zh-Hant |

Les codes `my`, `pa-Guru` et `tl` restent disponibles dans l’application, les guides, sur le site préparé et dans les résumés GitHub. Le birman n’a pas de code Store documenté dans le référentiel utilisé. Confirmer le script et le marché avant d’envisager `pa-IN` pour le pendjabi gurmukhi. Confirmer séparément l’adéquation éditoriale de `fil-PH` pour le tagalog. Ne pas substituer automatiquement ces candidats.

## Vérifications humaines et mise en production

1. Faire relire en priorité le birman, le haoussa, le swahili, les deux écritures du pendjabi et de l’ouzbek, l’irlandais et le maltais. Vérifier les libellés risqués en contexte, notamment l’écrasement, le remplacement vide, le remplissage et l’ordre des octets.
2. Faire contrôler les notices, les chemins de préférences, la conservation de l’historique, les fonctions de bureau et le support par les responsables compétents. La politique publique dispose d’ancres en anglais, allemand, français et néerlandais. Les autres langues ont un lien explicitement identifié comme anglais.
3. Vérifier les droits, la version, les marchés et les fiches courantes avant toute action autorisée. Obtenir un export Partner Center récent, vérifier les écarts et conserver toute évolution légitime. Une identité de champ ou une URL ne garantit pas une image identique.

## Sources et reproduction locale

- [Architecture et repli](localization.md), [registre des locales](../localization/locales.xml), [glossaire](../localization/glossary.md) et [revue linguistique détaillée](../localization/linguistic-review.md).
- [Guides par langue](user-guides.md), [fiches et galeries](../store/Languages.md), [règles de publication](../store/Listing.md) et [procédure de comparaison](../store/Publication.md).
- [Maintenance incrémentale](translation-maintenance.md), [contrôles techniques](localization-validation.md) et [vérifications visuelles](desktop-validation.md). Les rapports d’exécution et captures résident dans `bin/` et restent hors du dépôt.
