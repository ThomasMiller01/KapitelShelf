# Changelog

## [0.7.0](https://github.com/ThomasMiller01/KapitelShelf/compare/v0.6.0...v0.7.0) (2026-12-29)


### ⚠ BREAKING CHANGES

* [Frontend, Backend] upgrade to dotnet 11 & add initial mcp server support (readonly for now) (#486)

### Features

* [Frontend, Backend] manage your library with mcp including editing and deleting ([#488](https://github.com/ThomasMiller01/KapitelShelf/issues/488)) ([c0a889c](https://github.com/ThomasMiller01/KapitelShelf/commit/c0a889cc4abfe7c4863f60db1d29fe32bd4015de))
* [Frontend, Backend] upgrade to dotnet 11 & add initial mcp server support (readonly for now) ([#486](https://github.com/ThomasMiller01/KapitelShelf/issues/486)) ([f91701d](https://github.com/ThomasMiller01/KapitelShelf/commit/f91701dc7b518aa3c1d9a94b7182c4567d16b691))


### Bug Fixes

* [Frontend] allow importing .fb2 file on android ([#484](https://github.com/ThomasMiller01/KapitelShelf/issues/484)) ([8f3c9f4](https://github.com/ThomasMiller01/KapitelShelf/commit/8f3c9f48fbbc5cbaac521af8ba3f8a9185178f84))

## [0.6.0](https://github.com/ThomasMiller01/KapitelShelf/compare/v0.5.3...v0.6.0) (2026-12-29)


### ⚠ BREAKING CHANGES

* [Frontend, Backend] Support multiple authors per book (#474)
* [Frontend, Backend, Helm] Implement Authentication and Authorization (#468)

### Features

* [Frontend, Backend, Helm] Implement Authentication and Authorization ([#468](https://github.com/ThomasMiller01/KapitelShelf/issues/468)) ([d0cba17](https://github.com/ThomasMiller01/KapitelShelf/commit/d0cba175a87cb5e00241b171cbfdd1cb416f5c78)), closes [#456](https://github.com/ThomasMiller01/KapitelShelf/issues/456) [#462](https://github.com/ThomasMiller01/KapitelShelf/issues/462) [#463](https://github.com/ThomasMiller01/KapitelShelf/issues/463) [#465](https://github.com/ThomasMiller01/KapitelShelf/issues/465) [#466](https://github.com/ThomasMiller01/KapitelShelf/issues/466) [#467](https://github.com/ThomasMiller01/KapitelShelf/issues/467)
* [Frontend, Backend] add a cloudstorage detail page ([#475](https://github.com/ThomasMiller01/KapitelShelf/issues/475)) ([5de3a88](https://github.com/ThomasMiller01/KapitelShelf/commit/5de3a8861061128a2fd253c73135f2fb8139ff9b))
* [Frontend, Backend] add new profile image "Sierra" to the "Chicks" category ([#460](https://github.com/ThomasMiller01/KapitelShelf/issues/460)) ([d07452e](https://github.com/ThomasMiller01/KapitelShelf/commit/d07452e2765d4149dfb1664b8635e10dc3e949aa))
* [Frontend, Backend] add shelves to let users organize their series into shelves ([#479](https://github.com/ThomasMiller01/KapitelShelf/issues/479)) ([cb9068d](https://github.com/ThomasMiller01/KapitelShelf/commit/cb9068d72a12bc86bd883fd8c30a7db4beadbe36))
* [Frontend, Backend] get page number from epubs ([#476](https://github.com/ThomasMiller01/KapitelShelf/issues/476)) ([109e064](https://github.com/ThomasMiller01/KapitelShelf/commit/109e064a4831bcd393a1cb77125a27f15d427265))
* [Frontend, Backend] give each profile its own library + improved UI ([#480](https://github.com/ThomasMiller01/KapitelShelf/issues/480)) ([842e4a9](https://github.com/ThomasMiller01/KapitelShelf/commit/842e4a96ca8231d7bd4f7c6405354bad7a588bdb))
* [Frontend, Backend] improve watchlist usability ([#455](https://github.com/ThomasMiller01/KapitelShelf/issues/455)) ([d4594e0](https://github.com/ThomasMiller01/KapitelShelf/commit/d4594e076d1ea2a274951f3105329ba42d86c758))
* [Frontend, Backend] Support multiple authors per book ([#474](https://github.com/ThomasMiller01/KapitelShelf/issues/474)) ([0a96b18](https://github.com/ThomasMiller01/KapitelShelf/commit/0a96b1854ab27d6318359ef1fa9706642914197c))
* [Frontend] let series be shown as multiple books stacked behind instead of single book ([#453](https://github.com/ThomasMiller01/KapitelShelf/issues/453)) ([6605610](https://github.com/ThomasMiller01/KapitelShelf/commit/6605610b80c30926d906d9a4d4a2c469f0cd48fc))


### Bug Fixes

* [Backend] update Amazon watchlist scraper to only fetch volumes after the latest owned volume ([#461](https://github.com/ThomasMiller01/KapitelShelf/issues/461)) ([6b1db51](https://github.com/ThomasMiller01/KapitelShelf/commit/6b1db51c00a59d8bb32764a10e870563696c966b))
* [Frontend, Backend] add google api key to settings to allow google books api metadata scraping ([#478](https://github.com/ThomasMiller01/KapitelShelf/issues/478)) ([432d796](https://github.com/ThomasMiller01/KapitelShelf/commit/432d796ae748f1f58535296484477e5f4bcc76d2))
* [Frontend, Backend] amazon watchlist failed to detect more than the first 20 volumes of a series ([#454](https://github.com/ThomasMiller01/KapitelShelf/issues/454)) ([83868f1](https://github.com/ThomasMiller01/KapitelShelf/commit/83868f125cc9f8e3251ce35df7ceae99618642f4))

## [0.5.3](https://github.com/ThomasMiller01/KapitelShelf/compare/v0.5.2...v0.5.3) (2026-12-20)


### Features

* [Frontend, Backend] make watchlist updating more robust ([#448](https://github.com/ThomasMiller01/KapitelShelf/issues/448)) ([9534fb7](https://github.com/ThomasMiller01/KapitelShelf/commit/9534fb7b804b3393ee91bc5b54882caaa558f32b))


### Bug Fixes

* [Frontend] allow mobile text selection in page-turn zones ([#444](https://github.com/ThomasMiller01/KapitelShelf/issues/444)) ([6a9302a](https://github.com/ThomasMiller01/KapitelShelf/commit/6a9302a160e4f981347f641e649a8b1f0bac33c2))
* [Helm] increase LibreTranslate and Wiktapi resource limits ([#442](https://github.com/ThomasMiller01/KapitelShelf/issues/442)) ([ab884b9](https://github.com/ThomasMiller01/KapitelShelf/commit/ab884b9b637c75c73fb698daaa6f5bca18c4b1a1))
* [Helm] prevent WiktApi restart loops after an import OOM ([#445](https://github.com/ThomasMiller01/KapitelShelf/issues/445)) ([d5bd5db](https://github.com/ThomasMiller01/KapitelShelf/commit/d5bd5dbad1eac3f04362ca04a9850ca8f25ccc00))

## [0.5.2](https://github.com/ThomasMiller01/KapitelShelf/compare/v0.5.1...v0.5.2) (2026-12-13)


### Features

* [Frontend, Backend, Helm] add dictionary lookup when selecting a word ([#425](https://github.com/ThomasMiller01/KapitelShelf/issues/425)) ([848f0f9](https://github.com/ThomasMiller01/KapitelShelf/commit/848f0f9dfbc1d61d4bad0f66bd1ea1ca3fa7f8de))
* [Frontend, Backend, Helm] add translator to book reader ([#423](https://github.com/ThomasMiller01/KapitelShelf/issues/423)) ([e8a60a1](https://github.com/ThomasMiller01/KapitelShelf/commit/e8a60a1a0434dd29c8e503dedde7ada6c46d3ed7))
* [Frontend] add proper images for loading, not found and error feedback ([#422](https://github.com/ThomasMiller01/KapitelShelf/issues/422)) ([11c11a4](https://github.com/ThomasMiller01/KapitelShelf/commit/11c11a4b517341aacf8b19fb33baceeb62f2fb39))


### Bug Fixes

* [Frontend] increase top margin in the "settings" view to not let the camera bumb hide content ([#421](https://github.com/ThomasMiller01/KapitelShelf/issues/421)) ([aa47f3c](https://github.com/ThomasMiller01/KapitelShelf/commit/aa47f3cd0dba38263601251c7f79c6f5cf5e5092))
* [Frontend] use the book's page count as the reader maximum when it is set ([#420](https://github.com/ThomasMiller01/KapitelShelf/issues/420)) ([a443d27](https://github.com/ThomasMiller01/KapitelShelf/commit/a443d27ba833087eb26896631fddd74c09717ac5))

## [0.5.1](https://github.com/ThomasMiller01/KapitelShelf/compare/v0.5.0...v0.5.1) (2026-12-12)


### Bug Fixes

* [Frontend] prevent text clipping in book reader ([#415](https://github.com/ThomasMiller01/KapitelShelf/issues/415)) ([6e37cae](https://github.com/ThomasMiller01/KapitelShelf/commit/6e37caec5d18067d07dbd8798d9344503c8f9d11))

## [0.5.0](https://github.com/ThomasMiller01/KapitelShelf/compare/v0.4.0...v0.5.0) (2026-12-12)


### ⚠ BREAKING CHANGES

* [Frontend, Backend] rewrite the book reader (#412)
* [Helm] make minimal bundled database default instead of bitnami helm subchart (#408)

### Code Refactoring

* [Frontend, Backend] rewrite the book reader ([#412](https://github.com/ThomasMiller01/KapitelShelf/issues/412)) ([85df2dc](https://github.com/ThomasMiller01/KapitelShelf/commit/85df2dc0b36d779a6960003837e7b241c22180f4))
* [Helm] make minimal bundled database default instead of bitnami helm subchart ([#408](https://github.com/ThomasMiller01/KapitelShelf/issues/408)) ([f3ccb10](https://github.com/ThomasMiller01/KapitelShelf/commit/f3ccb1082826b9655f70ee39ab5a2457a2deb0c3))

## 0.4.0 (2026-11-01)


### Features

* [Frontend, Backend, Helm] new release workflow ([#401](https://github.com/ThomasMiller01/KapitelShelf/issues/401)) ([9bb6058](https://github.com/ThomasMiller01/KapitelShelf/commit/9bb60585a25f15ab73e2788ea8714f508383cd35))
* [Frontend, Backend] store the reading position in the book reader ([#399](https://github.com/ThomasMiller01/KapitelShelf/issues/399)) ([d6c4f57](https://github.com/ThomasMiller01/KapitelShelf/commit/d6c4f57c24f16beacba52e570b02eb6d4554e3a3))


### Bug Fixes

* [Frontend] build android ([#381](https://github.com/ThomasMiller01/KapitelShelf/issues/381)) ([b8ce11d](https://github.com/ThomasMiller01/KapitelShelf/commit/b8ce11dbaba7ae07829f2fd88c3a4b27da3cae43))

## 0.3.5 and earlier - Historical component releases

Before unified releases, Frontend, Backend, and Helm were versioned independently. Their original release notes, dates, and links are preserved below.

### Frontend

#### [0.3.4](https://github.com/ThomasMiller01/KapitelShelf/compare/frontend@0.3.2...frontend@0.3.4) (2026-02-12)


##### Features

* Add feature to generate tags and categories with AI ([#372](https://github.com/ThomasMiller01/KapitelShelf/issues/372)) ([483d451](https://github.com/ThomasMiller01/KapitelShelf/commit/483d45169519f34c1cd67032455b665d1ec0e3a8))
* Add user based book metadata like rating and comments ([#374](https://github.com/ThomasMiller01/KapitelShelf/issues/374)) ([d2516a6](https://github.com/ThomasMiller01/KapitelShelf/commit/d2516a679faa1e0a604c8c05172f3163a6c23f43))
* manage library by allowing a user to manage books, series, authors, categories and tags in bulk ([#369](https://github.com/ThomasMiller01/KapitelShelf/issues/369)) ([247cfb1](https://github.com/ThomasMiller01/KapitelShelf/commit/247cfb10cfe84048bb5530fbf166a788fb47e5d6))
* set custom series rating in addition to calculated rating ([#377](https://github.com/ThomasMiller01/KapitelShelf/issues/377)) ([53d8e1c](https://github.com/ThomasMiller01/KapitelShelf/commit/53d8e1cf1aa51747b8b249b7593654a73580a5d5))


##### Bug Fixes

* android build ([#341](https://github.com/ThomasMiller01/KapitelShelf/issues/341)) ([3a1b735](https://github.com/ThomasMiller01/KapitelShelf/commit/3a1b735aad95d89e3f85c28d6866e68daa94782e))
* mobile bottom navigation being white ([#359](https://github.com/ThomasMiller01/KapitelShelf/issues/359)) ([a3bb254](https://github.com/ThomasMiller01/KapitelShelf/commit/a3bb2542273d6db8b17e6921b1e0192d7b0f319f))
* ScrollableList has one additional element in some cases ([#357](https://github.com/ThomasMiller01/KapitelShelf/issues/357)) ([2b0c80d](https://github.com/ThomasMiller01/KapitelShelf/commit/2b0c80d3dc60efc80ad4e4b24c481baba34e3c94))

#### [0.3.3](https://github.com/ThomasMiller01/KapitelShelf/compare/frontend@0.3.2...frontend@0.3.3) (2026-01-14)


##### Features

* Add a notification system ([#346](https://github.com/ThomasMiller01/KapitelShelf/issues/346)) ([2e4d8da](https://github.com/ThomasMiller01/KapitelShelf/commit/2e4d8da6351ab3333c52426f762b128318edbb33))
* Improve watchlist scraping strategy ([#347](https://github.com/ThomasMiller01/KapitelShelf/issues/347)) ([b2dbf5b](https://github.com/ThomasMiller01/KapitelShelf/commit/b2dbf5ba13635a69c237ca88a7fea2ce7b16ad85))
* Enable light mode option ([#347](https://github.com/ThomasMiller01/KapitelShelf/issues/348)) ([bb50dca](https://github.com/ThomasMiller01/KapitelShelf/commit/bb50dca8f0c3d3387742d853649c350c230a40ad))
* Show next watchlist releases on home page ([#350](https://github.com/ThomasMiller01/KapitelShelf/issues/350)) ([76ec3f9](https://github.com/ThomasMiller01/KapitelShelf/commit/76ec3f9c03661a24c6512163bde1f8d835cf404d))
* Add autocomplete when editing books for series, author, category and tag ([#353](https://github.com/ThomasMiller01/KapitelShelf/issues/353)) ([307cb33](https://github.com/ThomasMiller01/KapitelShelf/commit/307cb33c373cf8c8bc5b8ec59be555f261b1f882))

##### Bug Fixes

* mobile bottom navigation being white ([#359](https://github.com/ThomasMiller01/KapitelShelf/issues/359)) ([a3bb254](https://github.com/ThomasMiller01/KapitelShelf/commit/a3bb2542273d6db8b17e6921b1e0192d7b0f319f))
* ScrollableList has one additional element in some cases ([#357](https://github.com/ThomasMiller01/KapitelShelf/issues/357)) ([2b0c80d](https://github.com/ThomasMiller01/KapitelShelf/commit/2b0c80d3dc60efc80ad4e4b24c481baba34e3c94))

#### [0.3.2](https://github.com/ThomasMiller01/KapitelShelf/compare/frontend@0.3.1...frontend@0.3.2) (2025-10-09)


##### Features

* add released book from watchlist to library ([#333](https://github.com/ThomasMiller01/KapitelShelf/issues/333)) ([9d152cb](https://github.com/ThomasMiller01/KapitelShelf/commit/9d152cbd4a85568bf7cc41a33fda9428973630ee))
* add watchlist to automatically check for new volumes of series ([#329](https://github.com/ThomasMiller01/KapitelShelf/issues/329)) ([75d146c](https://github.com/ThomasMiller01/KapitelShelf/commit/75d146c39a0d243901597b4085716c7b514f0446))
* added experimental setting to use "rclone bisync" instead of "rclone sync" ([#316](https://github.com/ThomasMiller01/KapitelShelf/issues/316)) ([999afda](https://github.com/ThomasMiller01/KapitelShelf/commit/999afda61d385120d52f6903644e0bf76b009f2d))
* import book from amazon asin ([#324](https://github.com/ThomasMiller01/KapitelShelf/issues/324)) ([d2b063a](https://github.com/ThomasMiller01/KapitelShelf/commit/d2b063ac31da9c80688485613b14cdd879bcf810))
* improve watchlist algorithm to extract new kindle volumes ([#337](https://github.com/ThomasMiller01/KapitelShelf/issues/337)) ([a7cc346](https://github.com/ThomasMiller01/KapitelShelf/commit/a7cc346d3bcbaf1baf21df197f0fe405442514f8))
* lock rotation on android to portrait ([#319](https://github.com/ThomasMiller01/KapitelShelf/issues/319)) ([440021e](https://github.com/ThomasMiller01/KapitelShelf/commit/440021e057fbddb7a7aa07575870bc326fe15f19))
* optimize for android ([#327](https://github.com/ThomasMiller01/KapitelShelf/issues/327)) ([f2dd57d](https://github.com/ThomasMiller01/KapitelShelf/commit/f2dd57d87399567503f4b1d4ff472dbb12ac0c90))
* replace AutoMapper ([#335](https://github.com/ThomasMiller01/KapitelShelf/issues/335)) ([3759f19](https://github.com/ThomasMiller01/KapitelShelf/commit/3759f19e83e89e355489f8ad8f41225df3929365))


##### Bug Fixes

* close "add book" menu after clicking on one of the options ([#321](https://github.com/ThomasMiller01/KapitelShelf/issues/321)) ([cc7d4fc](https://github.com/ThomasMiller01/KapitelShelf/commit/cc7d4fcd5907bf96bd417aea98371693d4a4316e))
* frontend build ([#314](https://github.com/ThomasMiller01/KapitelShelf/issues/314)) ([5dd6413](https://github.com/ThomasMiller01/KapitelShelf/commit/5dd6413328907beff04806025aa9155a0719163a))

#### [0.3.1](https://github.com/ThomasMiller01/KapitelShelf/compare/frontend@0.3.0-fix-build...frontend@0.3.1) (2025-09-21)


##### Features

* Android apk build ([#305](https://github.com/ThomasMiller01/KapitelShelf/issues/305)) ([cb5ea75](https://github.com/ThomasMiller01/KapitelShelf/commit/cb5ea75a4a02d2cd2b5e07f0c3a400de737aa020))
* Optimize Android App for first release ([#311](https://github.com/ThomasMiller01/KapitelShelf/issues/311)) ([546e8d6](https://github.com/ThomasMiller01/KapitelShelf/commit/546e8d677cfb624a64b9f25eb648d24a1614150c))
* Sync User Settings across different devices ([#304](https://github.com/ThomasMiller01/KapitelShelf/issues/304)) ([1ad38b2](https://github.com/ThomasMiller01/KapitelShelf/commit/1ad38b262132ec773167d7a68ab6e46bb4875a2f))


##### Bug Fixes

* Load images on Android ([#310](https://github.com/ThomasMiller01/KapitelShelf/issues/310)) ([d2c869f](https://github.com/ThomasMiller01/KapitelShelf/commit/d2c869ffd3eebd50a74f0783811916a418689563))
* Redirect after adding a new CloudStorage ([#308](https://github.com/ThomasMiller01/KapitelShelf/issues/308)) ([8067fa7](https://github.com/ThomasMiller01/KapitelShelf/commit/8067fa7d8faf64f6bac4d75ad1c553c56f70f207))

#### [0.3.0](https://github.com/ThomasMiller01/KapitelShelf/compare/frontend@0.2.2...frontend@0.3.0) (2025-09-06)


##### ⚠ BREAKING CHANGES

* remove deprecated `/series/summary` endpoint (#286)

##### Features

* add "Chico" profile image ([#268](https://github.com/ThomasMiller01/KapitelShelf/issues/268)) ([47a7254](https://github.com/ThomasMiller01/KapitelShelf/commit/47a725469b330992e004b394b7ec6864763fd191))
* add "Ellie" profile avatar ([#290](https://github.com/ThomasMiller01/KapitelShelf/issues/290)) ([289fd42](https://github.com/ThomasMiller01/KapitelShelf/commit/289fd42fe6586b6be241a69f23a943b72530ce3f))
* add "Le Chonky Boy" profile image ([#284](https://github.com/ThomasMiller01/KapitelShelf/issues/284)) ([ef39365](https://github.com/ThomasMiller01/KapitelShelf/commit/ef3936505fe925173b61918a0c2ae72bd58132f3))
* add "Little Stinky" profile image ([#282](https://github.com/ThomasMiller01/KapitelShelf/issues/282)) ([7c5f04b](https://github.com/ThomasMiller01/KapitelShelf/commit/7c5f04bddef61289debaaf81e7ef46adcec95533))
* add basic support for OneDrive cloud storages ([#274](https://github.com/ThomasMiller01/KapitelShelf/issues/274)) ([b0e4004](https://github.com/ThomasMiller01/KapitelShelf/commit/b0e4004b5ccfda12e6383744ce91f372197fd91d))
* add confirmation dialog to delete cloud storage action ([#293](https://github.com/ThomasMiller01/KapitelShelf/issues/293)) ([5c7adba](https://github.com/ThomasMiller01/KapitelShelf/commit/5c7adbabd665189aba1bde0023131b9253be7df3))
* add profile image "Riley" ([#262](https://github.com/ThomasMiller01/KapitelShelf/issues/262)) ([e2304e8](https://github.com/ThomasMiller01/KapitelShelf/commit/e2304e8b313b9ba3f2ad351938e6534415bd11f4))
* add profile images "Muggy Malheur", "Cheery Chino", "Sunny Tome", "FR E SH A VOCA DO" and "Tailywink" ([#260](https://github.com/ThomasMiller01/KapitelShelf/issues/260)) ([acbb14b](https://github.com/ThomasMiller01/KapitelShelf/commit/acbb14bcb0e97837936c6bb842de6d10458dfd08))
* add support for background tasks ([#264](https://github.com/ThomasMiller01/KapitelShelf/issues/264)) ([1d681ec](https://github.com/ThomasMiller01/KapitelShelf/commit/1d681ec54458de65a41e82cd4aa4d5dada003445))
* change user profile image and color ([#258](https://github.com/ThomasMiller01/KapitelShelf/issues/258)) ([befd5fb](https://github.com/ThomasMiller01/KapitelShelf/commit/befd5fbee8c997bc343d4db1bf3a957e2b08f73a))
* change user profiles ([#248](https://github.com/ThomasMiller01/KapitelShelf/issues/248)) ([1f4658e](https://github.com/ThomasMiller01/KapitelShelf/commit/1f4658e5a6f1673f43a63235504b2e8a0fcbe3bc))
* create user profile ([#255](https://github.com/ThomasMiller01/KapitelShelf/issues/255)) ([0a203dd](https://github.com/ThomasMiller01/KapitelShelf/commit/0a203dd4c3e025bcec5f1b9e683aabc9a1eb39d9))
* display last visited books on home page ([#253](https://github.com/ThomasMiller01/KapitelShelf/issues/253)) ([34a697c](https://github.com/ThomasMiller01/KapitelShelf/commit/34a697cec3b0fd4c68c977da58bcb1b54eaf8c4b))
* download/remove/sync cloud storages ([#276](https://github.com/ThomasMiller01/KapitelShelf/issues/276)) ([07b9d6a](https://github.com/ThomasMiller01/KapitelShelf/commit/07b9d6a17e48feb8e509273381323490a9299c56))
* hide task categories ([#285](https://github.com/ThomasMiller01/KapitelShelf/issues/285)) ([5da3b20](https://github.com/ThomasMiller01/KapitelShelf/commit/5da3b20e4b3212485dab0ae917bacdfa47cf502a))
* manage the user profile ([#257](https://github.com/ThomasMiller01/KapitelShelf/issues/257)) ([288bd39](https://github.com/ThomasMiller01/KapitelShelf/commit/288bd395e49f9495b23cf0a4561e223949d37db6))
* manage user via api ([#245](https://github.com/ThomasMiller01/KapitelShelf/issues/245)) ([321a789](https://github.com/ThomasMiller01/KapitelShelf/commit/321a78932189ed0c0e2c863f7b3e38304784f466))
* remove deprecated `/series/summary` endpoint ([#286](https://github.com/ThomasMiller01/KapitelShelf/issues/286)) ([e48d58a](https://github.com/ThomasMiller01/KapitelShelf/commit/e48d58acbc49cf824f23512bf7954c50cc1f62a5))
* select user profile ([#247](https://github.com/ThomasMiller01/KapitelShelf/issues/247)) ([1b23eb9](https://github.com/ThomasMiller01/KapitelShelf/commit/1b23eb95f3a743a41b1d6a5b4351bbe7503cb4b8))
* shown welcome screen once ([#241](https://github.com/ThomasMiller01/KapitelShelf/issues/241)) ([446d35a](https://github.com/ThomasMiller01/KapitelShelf/commit/446d35a42cc612463d00120165481f13df0a2482))
* wizard profile image ([#254](https://github.com/ThomasMiller01/KapitelShelf/issues/254)) ([de2b4af](https://github.com/ThomasMiller01/KapitelShelf/commit/de2b4af112a5d1204e9c578201b613e4c8f53db2))


#### [0.2.3](https://github.com/ThomasMiller01/KapitelShelf/compare/frontend@0.2.2...frontend@0.2.3) (2025-06-25)


##### Features

* merge a series into another one ([#233](https://github.com/ThomasMiller01/KapitelShelf/issues/233)) ([3f8a315](https://github.com/ThomasMiller01/KapitelShelf/commit/3f8a315b4c5341879fde70b256af083d81355889))
* navigate to book after creation ([#234](https://github.com/ThomasMiller01/KapitelShelf/issues/234)) ([164259a](https://github.com/ThomasMiller01/KapitelShelf/commit/164259af2c959459c3cb81a6b5ba5d35ad79752c))
* search-bar & search-results page ([#218](https://github.com/ThomasMiller01/KapitelShelf/issues/218)) ([2f2c500](https://github.com/ThomasMiller01/KapitelShelf/commit/2f2c500d7398dbb60ac15c75a8a85d7a81c62170))
* set notifications limit to 5 ([faa2ab0](https://github.com/ThomasMiller01/KapitelShelf/commit/faa2ab0a29fd44b1216efaecc43dc0855554b415))


##### Bug Fixes

* anchor ref attribute spelling error ([#231](https://github.com/ThomasMiller01/KapitelShelf/issues/231)) ([b2b2cc0](https://github.com/ThomasMiller01/KapitelShelf/commit/b2b2cc06867c82fe551b260bd5411b67f9147540))
* cover image doesnt fill available space ([#222](https://github.com/ThomasMiller01/KapitelShelf/issues/222)) ([11492c4](https://github.com/ThomasMiller01/KapitelShelf/commit/11492c4978eb7d49e493c991a9432c7018526bbf))
* load metadata cover via proxy ([51604d4](https://github.com/ThomasMiller01/KapitelShelf/commit/51604d4d6d84266b67797b431e2b2641d2a3bc95))
* no space between location and page number on search suggestions ([#224](https://github.com/ThomasMiller01/KapitelShelf/issues/224)) ([804ecaf](https://github.com/ThomasMiller01/KapitelShelf/commit/804ecaf11ef9f944d9eacdc409930f4de619bbc8))

#### [0.2.2](https://github.com/ThomasMiller01/KapitelShelf/compare/frontend@0.2.1...frontend@0.2.2) (2025-06-11)


##### Bug Fixes

* frontend build error ([c3b8884](https://github.com/ThomasMiller01/KapitelShelf/commit/c3b88842d0f2b8f6c631c02a7ca68867c786255b))

#### [0.2.1](https://github.com/ThomasMiller01/KapitelShelf/compare/frontend@0.2.0...frontend@0.2.1) (2025-06-11)

##### Features

- delete book ([#139](https://github.com/ThomasMiller01/KapitelShelf/issues/139)) ([33e9f39](https://github.com/ThomasMiller01/KapitelShelf/commit/33e9f3977915c9bd6ce65497c8e96e86726ba191))
- delete series ([#140](https://github.com/ThomasMiller01/KapitelShelf/issues/140)) ([3888f74](https://github.com/ThomasMiller01/KapitelShelf/commit/3888f7431190800276ce58413b3899a6cc11b5e8))
- edit books ([#147](https://github.com/ThomasMiller01/KapitelShelf/issues/147)) ([e1e6228](https://github.com/ThomasMiller01/KapitelShelf/commit/e1e62286f74bd35435fb00b49d2b3fb2202bc898))
- edit series ([#148](https://github.com/ThomasMiller01/KapitelShelf/issues/148)) ([4352cc1](https://github.com/ThomasMiller01/KapitelShelf/commit/4352cc1e60f039e52c66d62b0e2b56a74bbc351c))
- import book metadata from OpenLibrary ([#189](https://github.com/ThomasMiller01/KapitelShelf/issues/189)) ([5398492](https://github.com/ThomasMiller01/KapitelShelf/commit/5398492e307f1534224c58fd1a8242f9d5a1ca0c))
- import books in bulk from .csv ([#179](https://github.com/ThomasMiller01/KapitelShelf/issues/179)) ([eca6ac6](https://github.com/ThomasMiller01/KapitelShelf/commit/eca6ac6d910eb0d47da12b04f53c0a4008fce2c0))
- import metadata from amazon ([#196](https://github.com/ThomasMiller01/KapitelShelf/issues/196)) ([2c64ff2](https://github.com/ThomasMiller01/KapitelShelf/commit/2c64ff274392171fad965a9ce24da3a6e97cd0c7))
- import metadata from google ([#198](https://github.com/ThomasMiller01/KapitelShelf/issues/198)) ([4bf456e](https://github.com/ThomasMiller01/KapitelShelf/commit/4bf456e2c7c8f99e73d805d229ba290bd0ffcc8f))
- show volumes count for series on library page ([#150](https://github.com/ThomasMiller01/KapitelShelf/issues/150)) ([50bc2af](https://github.com/ThomasMiller01/KapitelShelf/commit/50bc2af6eb95561d2a275c524ed198a8c3549ddc))

##### Bug Fixes

- book card metadata box not full width ([#182](https://github.com/ThomasMiller01/KapitelShelf/issues/182)) ([77f8c0c](https://github.com/ThomasMiller01/KapitelShelf/commit/77f8c0c7c5fbe39ee6ea6046428d8426b86c8127))
- dont display a read/download button, if no book file is uploaded ([#184](https://github.com/ThomasMiller01/KapitelShelf/issues/184)) ([9c1d462](https://github.com/ThomasMiller01/KapitelShelf/commit/9c1d46289125829dda7109c43b1c49bc4df1ec9e))
- dont show volume number in metadata cover image ([#199](https://github.com/ThomasMiller01/KapitelShelf/issues/199)) ([62ac626](https://github.com/ThomasMiller01/KapitelShelf/commit/62ac626bb4c8cfbc0f1b74dc67ba39d47f987727))
- hide "pages" on book card, if page number is 0 or not set ([#173](https://github.com/ThomasMiller01/KapitelShelf/issues/173)) ([5f29808](https://github.com/ThomasMiller01/KapitelShelf/commit/5f298089df26bd4a4b2c9dec262b1eb0fb9f6a5e))
- import multiple files in sequence to prevent duplicate key errors ([#155](https://github.com/ThomasMiller01/KapitelShelf/issues/155)) ([a98e241](https://github.com/ThomasMiller01/KapitelShelf/commit/a98e2410842498324c81a576ec0e3c1a5eb8a3bb))
- set url for location type kindle, skoobe and onleihe when editing a book ([#202](https://github.com/ThomasMiller01/KapitelShelf/issues/202)) ([ef4372c](https://github.com/ThomasMiller01/KapitelShelf/commit/ef4372c998fe5840ba90a83c123aa1b828990f8c))

#### [0.2.0](https://github.com/ThomasMiller01/KapitelShelf/compare/frontend@0.1.2...frontend@0.2.0) (2025-05-09)

##### ⚠ BREAKING CHANGES

- load cover images via Api and not reacts public directory (#110)

##### Features

- import book from .fb2 file ([#126](https://github.com/ThomasMiller01/KapitelShelf/issues/126)) ([1551970](https://github.com/ThomasMiller01/KapitelShelf/commit/15519701928d80c4f2f9cd7f8e3f1e2cccd92e6f))
- import book from .pdf file ([#125](https://github.com/ThomasMiller01/KapitelShelf/issues/125)) ([aafb441](https://github.com/ThomasMiller01/KapitelShelf/commit/aafb4411530f4c40a841ab901c4d128eec4f9522))
- import book from doc/docx/odt/rtf ([#130](https://github.com/ThomasMiller01/KapitelShelf/issues/130)) ([c4ee296](https://github.com/ThomasMiller01/KapitelShelf/commit/c4ee2964bc0682209d32015488982f7aefc2050d))
- import book from file ([#124](https://github.com/ThomasMiller01/KapitelShelf/issues/124)) ([f92fe81](https://github.com/ThomasMiller01/KapitelShelf/commit/f92fe811d714b10d54971014bca2ecba2cfb0e1f))
- import book from text files ([#128](https://github.com/ThomasMiller01/KapitelShelf/issues/128)) ([7934f4e](https://github.com/ThomasMiller01/KapitelShelf/commit/7934f4e291385ed5ce19a7a7f0e199f2b448f657))
- import multiples files at once ([#134](https://github.com/ThomasMiller01/KapitelShelf/issues/134)) ([3637c4d](https://github.com/ThomasMiller01/KapitelShelf/commit/3637c4dd7860d370201e499af7f5174683a21025))
- improved general visibility of volume number on book cards ([#104](https://github.com/ThomasMiller01/KapitelShelf/issues/104)) ([c24b750](https://github.com/ThomasMiller01/KapitelShelf/commit/c24b750de3659499e899411da8999a83d05126c1))
- improved sizing of book/series cards on different view widths ([#105](https://github.com/ThomasMiller01/KapitelShelf/issues/105)) ([95c4b4d](https://github.com/ThomasMiller01/KapitelShelf/commit/95c4b4df5b7afea046e54b2482d5546f0a7a04b1))
- load cover images via Api and not reacts public directory ([#110](https://github.com/ThomasMiller01/KapitelShelf/issues/110)) ([4eb38e6](https://github.com/ThomasMiller01/KapitelShelf/commit/4eb38e634f0a88a9ff41c8ad7b83c8aee0cf13ea))
- Notification to navigate to book after creation ([#102](https://github.com/ThomasMiller01/KapitelShelf/issues/102)) ([dd90d73](https://github.com/ThomasMiller01/KapitelShelf/commit/dd90d732cd3dbd9a2904d6ae522ea15280935f28))
- upload book files ([5628dd3](https://github.com/ThomasMiller01/KapitelShelf/commit/5628dd32c870533fbc53849ff4fdb23defa7a7c2))

##### Bug Fixes

- corrected "Category" label on "Create Book" page ([#113](https://github.com/ThomasMiller01/KapitelShelf/issues/113)) ([b2747aa](https://github.com/ThomasMiller01/KapitelShelf/commit/b2747aa9ac21ed13a0c11824f667109b8db0a153))

#### 0.1.2 (2025-05-04)

##### Features

- "Create Book" view ([#67](https://github.com/ThomasMiller01/KapitelShelf/issues/67)) ([6d80f84](https://github.com/ThomasMiller01/KapitelShelf/commit/6d80f8460fff46eb77f1290269d4b408a3a95133))
- "Not Implemented" notification ([#60](https://github.com/ThomasMiller01/KapitelShelf/issues/60)) ([5fc176c](https://github.com/ThomasMiller01/KapitelShelf/commit/5fc176cff9b2d5bc5aac961d8b284a8bd4d3aa97))
- add notifications via notistack ([#45](https://github.com/ThomasMiller01/KapitelShelf/issues/45)) ([11b10fe](https://github.com/ThomasMiller01/KapitelShelf/commit/11b10fe02566fc6a6b7804cca2816cecff35582b))
- support "Upload Cover" ([#76](https://github.com/ThomasMiller01/KapitelShelf/issues/76)) ([b886367](https://github.com/ThomasMiller01/KapitelShelf/commit/b88636777bad94acb48877d7d2417ad2e28fe9f7))
- validation for "Create Book" page ([#74](https://github.com/ThomasMiller01/KapitelShelf/issues/74)) ([ebd0144](https://github.com/ThomasMiller01/KapitelShelf/commit/ebd0144341a98c53ef3a062e2ebc6d2758ac5547))

#### 0.1.1 (2025-04-28)

##### Features

- Load environment variables at runtime ([#33](https://github.com/ThomasMiller01/KapitelShelf/issues/33)) ([d4dc387](https://github.com/ThomasMiller01/KapitelShelf/commit/d4dc387497a3fee5de735120a9607539a81aaa03))

#### 0.1.0 (2025-04-26)

##### Features

- Initial Setup

### Backend

#### [0.3.5](https://github.com/ThomasMiller01/KapitelShelf/compare/api@0.3.3...api@0.3.5) (2026-02-12)


##### Features

* Add feature to generate tags and categories with AI ([#372](https://github.com/ThomasMiller01/KapitelShelf/issues/372)) ([483d451](https://github.com/ThomasMiller01/KapitelShelf/commit/483d45169519f34c1cd67032455b665d1ec0e3a8))
* Add user based book metadata like rating and comments ([#374](https://github.com/ThomasMiller01/KapitelShelf/issues/374)) ([d2516a6](https://github.com/ThomasMiller01/KapitelShelf/commit/d2516a679faa1e0a604c8c05172f3163a6c23f43))
* manage library by allowing a user to manage books, series, authors, categories and tags in bulk ([#369](https://github.com/ThomasMiller01/KapitelShelf/issues/369)) ([247cfb1](https://github.com/ThomasMiller01/KapitelShelf/commit/247cfb10cfe84048bb5530fbf166a788fb47e5d6))
* set custom series rating in addition to calculated rating ([#377](https://github.com/ThomasMiller01/KapitelShelf/issues/377)) ([53d8e1c](https://github.com/ThomasMiller01/KapitelShelf/commit/53d8e1cf1aa51747b8b249b7593654a73580a5d5))

#### [0.3.4](https://github.com/ThomasMiller01/KapitelShelf/compare/api@0.3.3...api@0.3.4) (2026-01-14)


##### Features

* Add a notification system ([#346](https://github.com/ThomasMiller01/KapitelShelf/issues/346)) ([2e4d8da](https://github.com/ThomasMiller01/KapitelShelf/commit/2e4d8da6351ab3333c52426f762b128318edbb33))
* Improve watchlist scraping strategy ([#347](https://github.com/ThomasMiller01/KapitelShelf/issues/347)) ([b2dbf5b](https://github.com/ThomasMiller01/KapitelShelf/commit/b2dbf5ba13635a69c237ca88a7fea2ce7b16ad85))
* Add autocomplete when editing books for series, author, category and tag ([#353](https://github.com/ThomasMiller01/KapitelShelf/issues/353)) ([307cb33](https://github.com/ThomasMiller01/KapitelShelf/commit/307cb33c373cf8c8bc5b8ec59be555f261b1f882))

#### [0.3.3](https://github.com/ThomasMiller01/KapitelShelf/compare/api@0.3.2...api@0.3.3) (2025-10-12)


##### Bug Fixes

* fixed adding book from watchlist to library ([#343](https://github.com/ThomasMiller01/KapitelShelf/issues/343)) ([cc6c4dd](https://github.com/ThomasMiller01/KapitelShelf/commit/cc6c4dd680b5f692f1862b671cde1b2d2fb5b393))

#### [0.3.2](https://github.com/ThomasMiller01/KapitelShelf/compare/api@0.3.1...api@0.3.2) (2025-10-09)


##### Features

* add released book from watchlist to library ([#333](https://github.com/ThomasMiller01/KapitelShelf/issues/333)) ([9d152cb](https://github.com/ThomasMiller01/KapitelShelf/commit/9d152cbd4a85568bf7cc41a33fda9428973630ee))
* add watchlist to automatically check for new volumes of series ([#329](https://github.com/ThomasMiller01/KapitelShelf/issues/329)) ([75d146c](https://github.com/ThomasMiller01/KapitelShelf/commit/75d146c39a0d243901597b4085716c7b514f0446))
* added experimental setting to use "rclone bisync" instead of "rclone sync" ([#316](https://github.com/ThomasMiller01/KapitelShelf/issues/316)) ([999afda](https://github.com/ThomasMiller01/KapitelShelf/commit/999afda61d385120d52f6903644e0bf76b009f2d))
* Android apk build ([#305](https://github.com/ThomasMiller01/KapitelShelf/issues/305)) ([cb5ea75](https://github.com/ThomasMiller01/KapitelShelf/commit/cb5ea75a4a02d2cd2b5e07f0c3a400de737aa020))
* import book from amazon asin ([#324](https://github.com/ThomasMiller01/KapitelShelf/issues/324)) ([d2b063a](https://github.com/ThomasMiller01/KapitelShelf/commit/d2b063ac31da9c80688485613b14cdd879bcf810))
* improve watchlist algorithm to extract new kindle volumes ([#337](https://github.com/ThomasMiller01/KapitelShelf/issues/337)) ([a7cc346](https://github.com/ThomasMiller01/KapitelShelf/commit/a7cc346d3bcbaf1baf21df197f0fe405442514f8))
* replace AutoMapper ([#335](https://github.com/ThomasMiller01/KapitelShelf/issues/335)) ([3759f19](https://github.com/ThomasMiller01/KapitelShelf/commit/3759f19e83e89e355489f8ad8f41225df3929365))
* Sync User Settings across different devices ([#304](https://github.com/ThomasMiller01/KapitelShelf/issues/304)) ([1ad38b2](https://github.com/ThomasMiller01/KapitelShelf/commit/1ad38b262132ec773167d7a68ab6e46bb4875a2f))


##### Bug Fixes

* cover images were not loaded on the book details page ([#318](https://github.com/ThomasMiller01/KapitelShelf/issues/318)) ([2d3f48d](https://github.com/ThomasMiller01/KapitelShelf/commit/2d3f48d538d47b92575b4267e77dbd00ddb76cca))

#### [0.3.1](https://github.com/ThomasMiller01/KapitelShelf/compare/api@0.3.0...api@0.3.1) (2025-09-08)


##### Bug Fixes

* set domain for cloudstorage configuration ([#301](https://github.com/ThomasMiller01/KapitelShelf/issues/301)) ([14adff3](https://github.com/ThomasMiller01/KapitelShelf/commit/14adff34ef30fe32b6c3eaa6e54a01fc980bf579))

#### [0.3.0](https://github.com/ThomasMiller01/KapitelShelf/compare/api@0.2.1...api@0.3.0) (2025-09-06)


##### ⚠ BREAKING CHANGES

* remove deprecated `/series/summary` endpoint (#286)

##### Features

* add "Chico" profile image ([#268](https://github.com/ThomasMiller01/KapitelShelf/issues/268)) ([47a7254](https://github.com/ThomasMiller01/KapitelShelf/commit/47a725469b330992e004b394b7ec6864763fd191))
* add "Ellie" profile avatar ([#290](https://github.com/ThomasMiller01/KapitelShelf/issues/290)) ([289fd42](https://github.com/ThomasMiller01/KapitelShelf/commit/289fd42fe6586b6be241a69f23a943b72530ce3f))
* add "Le Chonky Boy" profile image ([#284](https://github.com/ThomasMiller01/KapitelShelf/issues/284)) ([ef39365](https://github.com/ThomasMiller01/KapitelShelf/commit/ef3936505fe925173b61918a0c2ae72bd58132f3))
* add "Little Stinky" profile image ([#282](https://github.com/ThomasMiller01/KapitelShelf/issues/282)) ([7c5f04b](https://github.com/ThomasMiller01/KapitelShelf/commit/7c5f04bddef61289debaaf81e7ef46adcec95533))
* add basic support for OneDrive cloud storages ([#274](https://github.com/ThomasMiller01/KapitelShelf/issues/274)) ([b0e4004](https://github.com/ThomasMiller01/KapitelShelf/commit/b0e4004b5ccfda12e6383744ce91f372197fd91d))
* add profile image "Riley" ([#262](https://github.com/ThomasMiller01/KapitelShelf/issues/262)) ([e2304e8](https://github.com/ThomasMiller01/KapitelShelf/commit/e2304e8b313b9ba3f2ad351938e6534415bd11f4))
* add profile images "Muggy Malheur", "Cheery Chino", "Sunny Tome", "FR E SH A VOCA DO" and "Tailywink" ([#260](https://github.com/ThomasMiller01/KapitelShelf/issues/260)) ([acbb14b](https://github.com/ThomasMiller01/KapitelShelf/commit/acbb14bcb0e97837936c6bb842de6d10458dfd08))
* add support for background tasks ([#264](https://github.com/ThomasMiller01/KapitelShelf/issues/264)) ([1d681ec](https://github.com/ThomasMiller01/KapitelShelf/commit/1d681ec54458de65a41e82cd4aa4d5dada003445))
* change user profile image and color ([#258](https://github.com/ThomasMiller01/KapitelShelf/issues/258)) ([befd5fb](https://github.com/ThomasMiller01/KapitelShelf/commit/befd5fbee8c997bc343d4db1bf3a957e2b08f73a))
* display last visited books on home page ([#253](https://github.com/ThomasMiller01/KapitelShelf/issues/253)) ([34a697c](https://github.com/ThomasMiller01/KapitelShelf/commit/34a697cec3b0fd4c68c977da58bcb1b54eaf8c4b))
* download/remove/sync cloud storages ([#276](https://github.com/ThomasMiller01/KapitelShelf/issues/276)) ([07b9d6a](https://github.com/ThomasMiller01/KapitelShelf/commit/07b9d6a17e48feb8e509273381323490a9299c56))
* manage user via api ([#245](https://github.com/ThomasMiller01/KapitelShelf/issues/245)) ([321a789](https://github.com/ThomasMiller01/KapitelShelf/commit/321a78932189ed0c0e2c863f7b3e38304784f466))
* remove deprecated `/series/summary` endpoint ([#286](https://github.com/ThomasMiller01/KapitelShelf/issues/286)) ([e48d58a](https://github.com/ThomasMiller01/KapitelShelf/commit/e48d58acbc49cf824f23512bf7954c50cc1f62a5))
* scan cloud storages to import files ([#281](https://github.com/ThomasMiller01/KapitelShelf/issues/281)) ([9288c8d](https://github.com/ThomasMiller01/KapitelShelf/commit/9288c8d0bad20def63ed407dd4320b0fa47b15cb))


#### [0.2.2](https://github.com/ThomasMiller01/KapitelShelf/compare/api@0.2.1...api@0.2.2) (2025-06-25)


##### Features

* merge a series into another one ([#233](https://github.com/ThomasMiller01/KapitelShelf/issues/233)) ([3f8a315](https://github.com/ThomasMiller01/KapitelShelf/commit/3f8a315b4c5341879fde70b256af083d81355889))
* put migrator into api docker image to prevent mismatched api and migrator versions ([#227](https://github.com/ThomasMiller01/KapitelShelf/issues/227)) ([197e2e8](https://github.com/ThomasMiller01/KapitelShelf/commit/197e2e891dfc4cfd9be8965316715818479ff307))
* return https cover images for google metadata ([575ba70](https://github.com/ThomasMiller01/KapitelShelf/commit/575ba70b99fe8fdef26c9f0de648f64cebef5745))
* search-bar & search-results page ([#218](https://github.com/ThomasMiller01/KapitelShelf/issues/218)) ([2f2c500](https://github.com/ThomasMiller01/KapitelShelf/commit/2f2c500d7398dbb60ac15c75a8a85d7a81c62170))


##### Bug Fixes

* amazon metadata source did not return any books ([#221](https://github.com/ThomasMiller01/KapitelShelf/issues/221)) ([fea0be9](https://github.com/ThomasMiller01/KapitelShelf/commit/fea0be9ccac9f089128f728286a42534ff658728))
* load metadata cover via proxy ([51604d4](https://github.com/ThomasMiller01/KapitelShelf/commit/51604d4d6d84266b67797b431e2b2641d2a3bc95))

#### [0.2.1](https://github.com/ThomasMiller01/KapitelShelf/compare/api@0.2.0...api@0.2.1) (2025-06-11)

##### Features

- delete series ([#140](https://github.com/ThomasMiller01/KapitelShelf/issues/140)) ([3888f74](https://github.com/ThomasMiller01/KapitelShelf/commit/3888f7431190800276ce58413b3899a6cc11b5e8))
- edit books ([#147](https://github.com/ThomasMiller01/KapitelShelf/issues/147)) ([e1e6228](https://github.com/ThomasMiller01/KapitelShelf/commit/e1e62286f74bd35435fb00b49d2b3fb2202bc898))
- edit series ([#148](https://github.com/ThomasMiller01/KapitelShelf/issues/148)) ([4352cc1](https://github.com/ThomasMiller01/KapitelShelf/commit/4352cc1e60f039e52c66d62b0e2b56a74bbc351c))
- import book metadata from OpenLibrary ([#189](https://github.com/ThomasMiller01/KapitelShelf/issues/189)) ([5398492](https://github.com/ThomasMiller01/KapitelShelf/commit/5398492e307f1534224c58fd1a8242f9d5a1ca0c))
- import books in bulk from .csv ([#179](https://github.com/ThomasMiller01/KapitelShelf/issues/179)) ([eca6ac6](https://github.com/ThomasMiller01/KapitelShelf/commit/eca6ac6d910eb0d47da12b04f53c0a4008fce2c0))
- import metadata from amazon ([#196](https://github.com/ThomasMiller01/KapitelShelf/issues/196)) ([2c64ff2](https://github.com/ThomasMiller01/KapitelShelf/commit/2c64ff274392171fad965a9ce24da3a6e97cd0c7))
- import metadata from google ([#198](https://github.com/ThomasMiller01/KapitelShelf/issues/198)) ([4bf456e](https://github.com/ThomasMiller01/KapitelShelf/commit/4bf456e2c7c8f99e73d805d229ba290bd0ffcc8f))
- show volumes count for series on library page ([#150](https://github.com/ThomasMiller01/KapitelShelf/issues/150)) ([50bc2af](https://github.com/ThomasMiller01/KapitelShelf/commit/50bc2af6eb95561d2a275c524ed198a8c3549ddc))

##### Bug Fixes

- ignore yourself during edit book duplicate check ([#151](https://github.com/ThomasMiller01/KapitelShelf/issues/151)) ([52453fa](https://github.com/ThomasMiller01/KapitelShelf/commit/52453fa3ef744b31f82e94fd624ed68dd1b5708b))
- import multiple files in sequence to prevent duplicate key errors ([#155](https://github.com/ThomasMiller01/KapitelShelf/issues/155)) ([a98e241](https://github.com/ThomasMiller01/KapitelShelf/commit/a98e2410842498324c81a576ec0e3c1a5eb8a3bb))
- upload file during single book import ([#200](https://github.com/ThomasMiller01/KapitelShelf/issues/200)) ([d2da4a5](https://github.com/ThomasMiller01/KapitelShelf/commit/d2da4a568c5bdf97ec03c6af5520ffac4473fc80))

#### [0.2.0](https://github.com/ThomasMiller01/KapitelShelf/compare/api@0.1.1...api@0.2.0) (2025-05-09)

##### ⚠ BREAKING CHANGES

- load cover images via Api and not reacts public directory (#110)

##### Features

- import book from .fb2 file ([#126](https://github.com/ThomasMiller01/KapitelShelf/issues/126)) ([1551970](https://github.com/ThomasMiller01/KapitelShelf/commit/15519701928d80c4f2f9cd7f8e3f1e2cccd92e6f))
- import book from .pdf file ([#125](https://github.com/ThomasMiller01/KapitelShelf/issues/125)) ([aafb441](https://github.com/ThomasMiller01/KapitelShelf/commit/aafb4411530f4c40a841ab901c4d128eec4f9522))
- import book from doc/docx/odt/rtf ([#130](https://github.com/ThomasMiller01/KapitelShelf/issues/130)) ([c4ee296](https://github.com/ThomasMiller01/KapitelShelf/commit/c4ee2964bc0682209d32015488982f7aefc2050d))
- import book from file ([#124](https://github.com/ThomasMiller01/KapitelShelf/issues/124)) ([f92fe81](https://github.com/ThomasMiller01/KapitelShelf/commit/f92fe811d714b10d54971014bca2ecba2cfb0e1f))
- import book from text files ([#128](https://github.com/ThomasMiller01/KapitelShelf/issues/128)) ([7934f4e](https://github.com/ThomasMiller01/KapitelShelf/commit/7934f4e291385ed5ce19a7a7f0e199f2b448f657))
- load cover images via Api and not reacts public directory ([#110](https://github.com/ThomasMiller01/KapitelShelf/issues/110)) ([4eb38e6](https://github.com/ThomasMiller01/KapitelShelf/commit/4eb38e634f0a88a9ff41c8ad7b83c8aee0cf13ea))
- upload book files ([5628dd3](https://github.com/ThomasMiller01/KapitelShelf/commit/5628dd32c870533fbc53849ff4fdb23defa7a7c2))

#### 0.1.1 (2025-05-04)

##### Features

- add "create book" endpoint ([#54](https://github.com/ThomasMiller01/KapitelShelf/issues/54)) ([f727bd5](https://github.com/ThomasMiller01/KapitelShelf/commit/f727bd52e6679908f4b49ec3259909be55f26eb7))
- check for existing series, author, categories and tags when creating a book ([#72](https://github.com/ThomasMiller01/KapitelShelf/issues/72)) ([fec22bf](https://github.com/ThomasMiller01/KapitelShelf/commit/fec22bf3de1d947b5028c71ccac2c853b3d62c2a))
- support "Upload Cover" ([#76](https://github.com/ThomasMiller01/KapitelShelf/issues/76)) ([b886367](https://github.com/ThomasMiller01/KapitelShelf/commit/b88636777bad94acb48877d7d2417ad2e28fe9f7))

#### 0.1.0 (2025-04-26)

- Initial Setup

### Helm

#### [0.3.5](https://github.com/ThomasMiller01/KapitelShelf/compare/helm@0.3.4...helm@0.3.5) (2026-03-07)


##### Features

* add minimal bundled database as alternative to bitnami postgresql chart ([#389](https://github.com/ThomasMiller01/KapitelShelf/issues/389)) ([33c6414](https://github.com/ThomasMiller01/KapitelShelf/commit/33c64140e2f72880be8da96d42b7d86cae94219f))
* add Ollama subchart to KapitelShelf helm chart ([#385](https://github.com/ThomasMiller01/KapitelShelf/issues/385)) ([8f3d08a](https://github.com/ThomasMiller01/KapitelShelf/commit/8f3d08a337f73eedb57b4f50c0934ffd30f8a442))

#### [0.3.4](https://github.com/ThomasMiller01/KapitelShelf/compare/helm@0.3.3...helm@0.3.4) (2026-02-12)


##### Features

* bump frontend and api images ([01c5cff](https://github.com/ThomasMiller01/KapitelShelf/commit/01c5cff0f48214ecff15545a736e4eb532e6d595))

#### [0.3.3](https://github.com/ThomasMiller01/KapitelShelf/compare/helm@0.3.2...helm@0.3.3) (2026-01-14)


##### Features

* bump frontend and api images ([9eaa7ca](https://github.com/ThomasMiller01/KapitelShelf/commit/9eaa7caac6846f754298180ed6740243766b35a5))

#### [0.3.2](https://github.com/ThomasMiller01/KapitelShelf/compare/helm@0.3.1...helm@0.3.2) (2025-10-09)


##### Features

* add frontend, api and helm version to readme ([#326](https://github.com/ThomasMiller01/KapitelShelf/issues/326)) ([6c3abd1](https://github.com/ThomasMiller01/KapitelShelf/commit/6c3abd110bdf333f60fc3e2e9ed3a07e6b0740e6))

#### [0.3.1](https://github.com/ThomasMiller01/KapitelShelf/compare/helm@0.3.0...helm@0.3.1) (2025-09-08)

##### Bug Fixes

* set domain for cloudstorage configuration ([#301](https://github.com/ThomasMiller01/KapitelShelf/issues/301)) ([14adff3](https://github.com/ThomasMiller01/KapitelShelf/commit/14adff34ef30fe32b6c3eaa6e54a01fc980bf579))

#### [0.3.0](https://github.com/ThomasMiller01/KapitelShelf/compare/helm@0.2.2...helm@0.3.0) (2025-09-06)


##### ⚠ BREAKING CHANGES

* bump frontend and api versions in values ([5545669](https://github.com/ThomasMiller01/KapitelShelf/commit/55456693013ae488a12288105cb925f6efc602c8))

#### [0.2.2](https://github.com/ThomasMiller01/KapitelShelf/compare/helm@0.2.1...helm@0.2.2) (2025-06-25)


##### Features

* bump frontend and api images ([352c305](https://github.com/ThomasMiller01/KapitelShelf/commit/352c305de4266adb75ba96530eebe5caf980ff04))
* put migrator into api docker image to prevent mismatched api and migrator versions ([#227](https://github.com/ThomasMiller01/KapitelShelf/issues/227)) ([197e2e8](https://github.com/ThomasMiller01/KapitelShelf/commit/197e2e891dfc4cfd9be8965316715818479ff307))

#### [0.2.1](https://github.com/ThomasMiller01/KapitelShelf/compare/helm@0.2.0...helm@0.2.1) (2025-06-11)

##### Features

* new kapitelshelf release ([#110](https://github.com/ThomasMiller01/KapitelShelf/issues/110)) ([7661a84](https://github.com/ThomasMiller01/KapitelShelf/commit/7661a847d2b5c512dac4ed39270b7b13ec48c5e4))

#### [0.2.0](https://github.com/ThomasMiller01/KapitelShelf/compare/helm@0.1.5...helm@0.2.0) (2025-05-09)


##### ⚠ BREAKING CHANGES

* load cover images via Api and not reacts public directory (#110)

##### Features

* load cover images via Api and not reacts public directory ([#110](https://github.com/ThomasMiller01/KapitelShelf/issues/110)) ([4eb38e6](https://github.com/ThomasMiller01/KapitelShelf/commit/4eb38e634f0a88a9ff41c8ad7b83c8aee0cf13ea))


##### Bug Fixes

* delete migrator job after install/upgrade to prevent helm updating errors ([#103](https://github.com/ThomasMiller01/KapitelShelf/issues/103)) ([b1d3424](https://github.com/ThomasMiller01/KapitelShelf/commit/b1d3424b31ec4e9e0f60768fd5361122dd15490d))

#### 0.1.5 (2025-05-04)


##### Bug Fixes

* add port to external-database host ([ff4ea01](https://github.com/ThomasMiller01/KapitelShelf/commit/ff4ea018c316b3c662ba323ad457c3e32ae292ba))

#### 0.1.4 (2025-05-04)


##### Bug Fixes

* inconsistent PostgreSQL naming ([#88](https://github.com/ThomasMiller01/KapitelShelf/issues/88)) ([064d167](https://github.com/ThomasMiller01/KapitelShelf/commit/064d167afbe959c4fc25b1d85562fe35d6436af8))

#### 0.1.3 (2025-05-04)


##### Features

* support "Upload Cover" ([#76](https://github.com/ThomasMiller01/KapitelShelf/issues/76)) ([b886367](https://github.com/ThomasMiller01/KapitelShelf/commit/b88636777bad94acb48877d7d2417ad2e28fe9f7))


#### 0.1.2 (2025-04-29)


##### Bug Fixes

* use lowercase chart name for name-template ([#39](https://github.com/ThomasMiller01/KapitelShelf/issues/39)) ([2c286f8](https://github.com/ThomasMiller01/KapitelShelf/commit/2c286f8555b95959ebecd3baeea521de9d379da7))

#### 0.1.1 (2025-04-29)

##### Documentation

* Fix helm repo url in docs

#### 0.1.0 (2025-04-28)


##### Features

* Initial Setup
