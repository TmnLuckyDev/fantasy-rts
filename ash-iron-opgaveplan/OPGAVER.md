# Opgaveindeks

42 afgrænsede kort fordelt på syv roller. P0 åbner eller verificerer kernespillet og de tidlige målinger. P1 løfter kamp, helte, læsbarhed og skalering. P2 dækker udvidelser og produkthypoteser. Et eksisterende lokalt resultat kan opfylde en afhængighed med det samme.

## Arbejdsgrundlag og målinger

| Kort | Pri. | Ejer | Opgave | Forudsætter |
|---|---|---|---|---|
| [GR-01](kort/GR-01.md) | P0 | Arkitekt | Afstem den lokale build med backloggen | Klar ved lokal start |
| [GR-02](kort/GR-02.md) | P0 | Playtester | Etablér en gentagelig testkamp | GR-01 |
| [GR-03](kort/GR-03.md) | P0 | RTS-ekspert | Fastlæg hvad der skal føles som Ash & Iron | GR-01 |
| [GR-04](kort/GR-04.md) | P0 | Arkitekt | Fastlæg målebudget og sammenligningsgrundlag | GR-01 |

## En hel offlinekamp

| Kort | Pri. | Ejer | Opgave | Forudsætter |
|---|---|---|---|---|
| [KA-01](kort/KA-01.md) | P0 | Udvikler | Spil fra første arbejder til første soldat | GR-01, GR-03 |
| [KA-02](kort/KA-02.md) | P0 | Udvikler | Gør udforskning og kamp troværdig | KA-01 |
| [KA-03](kort/KA-03.md) | P0 | Udvikler | Lad modstanderen opbygge og angribe | KA-02 |
| [KA-04](kort/KA-04.md) | P0 | Udvikler | Gem en igangværende kamp og genoptag præcist | KA-02 |
| [KA-05](kort/KA-05.md) | P0 | Playtester | Gennemfør hele kampen i flytilstand | KA-03, KA-04, ST-01 |

## Touch, kameraføring og hærkontrol

| Kort | Pri. | Ejer | Opgave | Forudsætter |
|---|---|---|---|---|
| [ST-01](kort/ST-01.md) | P0 | Udvikler | Gør tap, træk og ordre entydige | KA-01 |
| [ST-02](kort/ST-02.md) | P1 | Udvikler | Få kamera og bevægelse til at glide | ST-01, GR-04 |
| [ST-03](kort/ST-03.md) | P0 | Udvikler | Få en hel gruppe gennem passagen | ST-01, KA-02 |
| [ST-04](kort/ST-04.md) | P1 | RTS-ekspert | Bedøm om hæren reagerer som forventet | KA-05, ST-03, GR-02 |
| [ST-05](kort/ST-05.md) | P1 | Udvikler | Find en truet gruppe og skift mellem base og front | ST-03, KA-02 |

## Helte, evner og modspil

| Kort | Pri. | Ejer | Opgave | Forudsætter |
|---|---|---|---|---|
| [HE-01](kort/HE-01.md) | P1 | RTS-ekspert | Fastlæg heltenes roller og modspil | GR-03 |
| [HE-02](kort/HE-02.md) | P1 | Udvikler | Rekruttér én helt pr. side | KA-05, HE-01 |
| [HE-03](kort/HE-03.md) | P1 | Udvikler | Giv Vanguard vægt i nærkamp | HE-02 |
| [HE-04](kort/HE-04.md) | P1 | Udvikler | Gør Pathfinder taktisk tydelig på afstand | HE-02 |
| [HE-05](kort/HE-05.md) | P1 | Udvikler | Bevar heltens udvikling ved gemning og genindsættelse | HE-02, KA-04 |
| [HE-06](kort/HE-06.md) | P1 | Udvikler | Styr helten med tommelfingeren midt i et slag | HE-03, HE-04, HE-05, ST-01 |
| [HE-07](kort/HE-07.md) | P1 | Udvikler | Giv modstanderens helt troværdige beslutninger | HE-03, HE-04, KA-03 |
| [HE-08](kort/HE-08.md) | P1 | RTS-ekspert | Afprøv om helten gør kampen mere interessant | HE-06, HE-07, ST-04 |

## Original art direction og kampfeedback

| Kort | Pri. | Ejer | Opgave | Forudsætter |
|---|---|---|---|---|
| [AR-01](kort/AR-01.md) | P0 | Art Director | Definér et originalt, læsbart formsprog | GR-01 |
| [AR-02](kort/AR-02.md) | P1 | Udvikler | Byg én færdig visuel prøve i den rigtige scene | AR-01, KA-02 |
| [AR-03](kort/AR-03.md) | P1 | Udvikler | Giv bevægelse og angreb tydelige positurer | AR-02, ST-03 |
| [AR-04](kort/AR-04.md) | P1 | Udvikler | Prioritér lyde og effekter i tæt kamp | AR-02, KA-02 |
| [AR-05](kort/AR-05.md) | P1 | Art Director | Godkend stilen ved faktisk spillestørrelse | AR-03, AR-04, HE-06 |

## Strategiske valg og kortdesign

| Kort | Pri. | Ejer | Opgave | Forudsætter |
|---|---|---|---|---|
| [TA-01](kort/TA-01.md) | P1 | RTS-ekspert | Design to reelle åbninger med forskelligt modspil | KA-05, HE-01 |
| [TA-02](kort/TA-02.md) | P1 | Udvikler | Byg et større landkort med valg af rute og ekspansion | KA-05, ST-03, TA-01 |
| [TA-03](kort/TA-03.md) | P2 | Udvikler | Gør enhedssammensætning og opgradering til et taktisk valg | TA-02, HE-08 |

## Store slag og stabil billedtid

SL-kortene er **spor A**, altså mindre kampe op til 100 mod 100 på Pixel 3. 1.000-enhedsmålet (spor B) bevises i skalaprototypen nedenfor, før SL-05 udvides til store slag.

| Kort | Pri. | Ejer | Opgave | Forudsætter |
|---|---|---|---|---|
| [SL-01](kort/SL-01.md) | P0 | Udvikler | Lav en reproducerbar belastningstest med kæmpende hære | GR-04, KA-02 |
| [SL-02](kort/SL-02.md) | P0 | Playtester | Find den første reelle flaskehals | SL-01, ST-03 |
| [SL-03](kort/SL-03.md) | P1 | Udvikler | Fjern den dyreste målte omkostning i simulationen | SL-02 |
| [SL-04](kort/SL-04.md) | P1 | Udvikler | Bevar silhuetter og billedtid med mange synlige enheder | SL-02, AR-02 |
| [SL-05](kort/SL-05.md) | P1 | Udvikler | Gør det store slag til en rigtig spiloplevelse | TA-02, HE-07, SL-01 |
| [SL-06](kort/SL-06.md) | P1 | Playtester | Mål store slag på Pixel 3, koldt og varmt | SL-05, SL-02, AR-04, HE-06 |
| [SL-07](kort/SL-07.md) | P1 | Reviewer | Kontrollér en tæt kamp efter afbrydelse og genoptagelse | SL-05, KA-04, HE-05 |

## Skalaprototype: 1.000 enheder (spor B, AI-150)

Arkitekturen og budgettet står i [AI-150](../docs/team/ai-150-scale-architecture.md). Laboratoriet er et separat Unity-projekt i `unity/ScaleLab/` og testes som Web-build i telefonens browser. Spor A (SL-01 til SL-07 ovenfor, 100 mod 100 på Pixel 3) fortsætter uændret som det mindre kampspor.

| ID | Pri. | Ejer | Opgave | Forudsætter |
|---|---|---|---|---|
| AI-151 | P0 | Udvikler | Skalalaboratorium v1: VAT, Flow Fields, spatial hash, bataljonsordrer og måle-HUD med eksport i én Web-build | Klar nu |
| AI-152 | P0 | Udvikler + Art Director | To originale standardsoldater på 300–600 trekanter med VAT-klip | AI-151 (VAT-format) |
| AI-153 | P0 | Playtester | Trappen 64/200/500/1000 i desktopbrowser, telefonvejledning og analyse | AI-151 |
| AI-154 | P1 | RTS-ekspert | Regler for bataljoner, herunder afvigelser | AI-150 |
| AI-155 | P1 | Udvikler | Bataljonsvalg og -ordrer med touch i laboratoriet | AI-151, AI-154 |
| AI-156 | P1 | Udvikler | Én helt pr. side og en områdeevne gennem spatial grid | AI-151, AI-155 |
| AI-157 | P0 | Reviewer + Playtester | Samlet mobilprøve før indholdsproduktion | AI-152, AI-153, AI-155, AI-156 |
| AI-158 | P1 | Udvikler | URP i hovedprojektet med uændret first-land | AI-157, Runtime-lås |
| AI-159 | P1 | Udvikler | Skirmish på skalakernen | AI-158, AI-143, AI-117b, AI-139 |

Native Android/iOS med Jobs+Burst er et navngivet, valgfrit kort uden nummer, indtil enhedstest er mulig igen.

## Spiltest, produkt og udgivelseskandidat

| Kort | Pri. | Ejer | Opgave | Forudsætter |
|---|---|---|---|---|
| [UD-01](kort/UD-01.md) | P1 | Udvikler | Lær spilleren de første ordrer gennem spillet | KA-05, ST-01 |
| [UD-02](kort/UD-02.md) | P1 | Playtester | Observer nye og tilbagevendende spilleres beslutninger | KA-05, HE-06, UD-01 |
| [UD-03](kort/UD-03.md) | P2 | Marketing | Find det øjeblik der sælger idéen | KA-05, AR-02 |
| [UD-04](kort/UD-04.md) | P2 | Marketing | Vurdér indtjening uden kampfordele og reklamepauser | UD-03 |
| [UD-05](kort/UD-05.md) | P1 | Reviewer | Afgør om builden er klar til ekstern spiltest | HE-08, AR-05, SL-06, SL-07, UD-01 |
