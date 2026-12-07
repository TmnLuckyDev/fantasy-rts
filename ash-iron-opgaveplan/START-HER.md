# Ash & Iron | Start her

[Opgaveindeks](OPGAVER.md) · [Måleplan](MAALEPLAN.md) · [Første opgave](kort/GR-01.md)

**Målet** er en original Unity-RTS til mobil, hvor spilleren kan bygge en økonomi, spejde, vælge en helt og føre to grupper gennem et tæt slag uden at miste overblikket. Første bevis er én god offlinekamp. Skalamålet er **1.000 levende, aktive og samtidigt synlige enheder i alt** på moderne mellemklassetelefoner. Det bevises først i et separat skalalaboratorium med URP, VAT, GPU-instancing og Flow Fields ([AI-150](../docs/team/ai-150-scale-architecture.md)). Det tidligere mål på **100 mod 100** er nu et særskilt spor for mindre kampe på Pixel 3.

## Hvilken version gælder?

På det gennemgåede `main` er `unity/` mobilprojektet, Phaser er spilreferencen, og AI-009 beskriver en fast Human-mod-Orc-kamp på `first-land`. AI-012 dokumenterer en Android-smoke-build. Der findes nyere lokalt arbejde hos ejeren. **GR-01 afgør, hvilke opgaver der faktisk mangler.** Vælg den relevante lokale build, og brug relevante lokale tests og beslutninger. En lille afprøvning kan være nok til at godkende eksisterende funktionalitet.

Referencen har allerede Vanguard og Pathfinder, én levende eller ventende helt pr. side samt regler for XP, evner og genindsættelse. I Unity beskriver AI-003 helte som udvidelsen efter den første læsbare kamp. Hold referencekampens fixtures stabile, og lad et senere skirmishregelsæt bære helte og store hære. Hvis den lokale version allerede har en velfungerende løsning, skal teamet bygge videre på den.

Planens kortnumre er lokale henvisninger. Koordinatoren knytter et kort til det eksisterende `AI-NNN` eller bruger næste ledige nummer, når arbejdet tages ind. Flere kort kan være delopgaver under AI-004, AI-011 eller AI-013. Registrér kun færdiggørelse i repoets fælles backlog.

## Milepæle og første arbejdsrunde

| Milepæl | Hvad spilleren skal kunne | Hvordan teamet træffer beslutningen |
|---|---|---|
| 1. Én god kamp | Fra startmenu til ødelagt HQ med touch, og videre efter gem/genåbn | KA-05 og den faktiske testkamp. Ved en manglende del repareres den korteste vej til næste spillerhandling. |
| 2. Kontrol og visuelt udtryk | Markere og flytte en gruppe, aflæse et træf og trække hele gruppen hjem gennem en passage | ST-03, ST-04 og et spilbart udsnit fra AR-02. Kamera, grafik og input vurderes ved samme mobilzoom. |
| 3. To meningsfulde helte | Vælge mellem to roller, bruge evnen på det rigtige tidspunkt og reagere på fjendens helt | HE-06, HE-08 og AR-05. Helte bærer deres evner, udvikling og betydning med sig gennem en gemning. |
| 4. Stort slag | Opbygge to store, lovlige hære, føre bataljoner, flankere med én af dem og bruge helten under pres | Skalaprototypen (AI-151 til AI-157) godkender 1.000 enheder i telefonens browser før indholdsproduktion. SL-05 beviser normal gameplaykapacitet. SL-06 måler spor A på Pixel 3. |
| 5. Ekstern spiltest | En ny spiller kan installere samme build og forstå første kamp | UD-05 samler beslutningen om testkandidaten. UD-02 undersøger efterfølgende oplevelse og spilletid. |

**Start i aften.** Giv arkitekten GR-01. Hvis det lokale spil kun starter op, arbejdes der videre under AI-004 med første manglende trin i KA-01 til KA-05. Hvis én fuld kamp allerede kan spilles, så lad Playtester gemme en reproducerbar kamp med GR-02 og Art Director vælge det vigtigste visuelle problem i AR-01. Hvis spilleren allerede kan bruge en helt og styre en hær, tæller eksisterende beviser med. Gå direkte til første ubesvarede spørgsmål i HE-08, AR-05 eller SL-02. Lad udvikleren tage én afgrænset implementering ad gangen.

**Afhængigheder er krav til adfærd eller bevis.** Et kort er klar, når de nævnte forudsætninger eksisterer i den lokale version. Design, testforberedelse og tidlig profilering kan begynde parallelt. Telefonadgang afgrænser fysisk godkendelse, mens de øvrige implementerings- og editoropgaver kan fortsætte.

## Sådan bruger de syv roller tid og tokens

| Rolle | Første passende opgave | Hvad næste agent får |
|---|---|---|
| Arkitekt · `game_architect` | GR-01 og GR-04 | Én valgt build, første åbne mangel, ansvarligt filområde og de aftalte måltal. |
| Udvikler · `game_coder` | Første ubeståede del af KA-01 til KA-04 eller ST-01 | Afgrænset ændring i den normale spilvej og dens målrettede test. |
| Playtester · `game_playtester` | GR-02, senere SL-02 | Ét seed eller save, kort ordreliste og målinger, som resten af teamet genbruger. |
| RTS-ekspert · `game_rts_gameplay_expert` | GR-03 eller HE-01 | Den konkrete beslutning, en spiller skal kunne træffe, og hvordan man afprøver den. |
| Art Director · `game_art_director` | AR-01 | Et visuelt udsnit med egne former, klare referencer og kriterier ved mobilzoom. |
| Reviewer · `game_reviewer` | Afprøv den mest risikofyldte påstand ved hver milepæl, senere SL-07 og UD-05 | Første modbevis eller bestået resultat med build og reproduktion. |
| Marketing · `game_marketing` | UD-03, når der findes en repræsentativ build | En intern formulering af spillerløftet, forankret i et bestemt øjeblik i spillet. |

Kør normalt én udførende agent og højst én specialist ad gangen pr. afgrænset opgave. Brug specialister parallelt, når de har forskellige spørgsmål til samme build eller klip. Art Director og RTS-ekspert leverer beslutningsgrundlag og vurderinger. Udvikleren integrerer produktionsændringer. En afgrænset lille rettelse kan ejes og verificeres af koordinatoren.

Send **kort-ID, lokal status, relevante filstier, eksisterende bevis og ønsket resultat**. Lad ejeren læse kortet og de nødvendige kilder. Koordinatoren skriver den delte backlog. Brug projektets kvotekontrol `node scripts/codex-team-usage.mjs` og den gældende lokale AGENTS.md-regel ved kvoteadvarsel. Bed om op til tre væsentlige fund. Genbrug testdata fra samme build ved uændret relevant adfærd. Sammenlign tokenforbrug kun ved tilgængelige brugstal for sammenligneligt arbejde.

## Fælles Definition of Done

1. Reproducér den aktuelle adfærd, og angiv hvilken forskel spilleren eller udvikleren skal kunne observere. Hvis alle kriterier allerede består, kan kortet afsluttes med det eksisterende bevis.
2. Opfyld **alle** kortets kriterier. Et gameplaykort afprøves gennem spillets normale indgang, og isolerede regeltests dækker hjørnetilfælde. Design- og analyseopgaver afsluttes med deres konkrete beslutning eller måling.
3. Kør de relaterede tests for de berørte systemer. Ved fælles regelændringer medtages de relevante Phaser-paritetstests. Ved synlige ændringer bruges samme scene, kamera og opløsning før og efter. Mærk fysisk telefon, emulator, editor og simuleret input korrekt.
4. Skriv build-ID eller commit plus lokale ændringer, enhed, testresultat, link til fælles bevis og én næste handling. For en APK er filens hash en enkel måde at genkende præcis den testede build.
5. Åbne kriterier beholder status og ejer i teamets eksisterende workflow. Offline-kamp, varme- og skalamålinger samt en beslutning om ekstern test har hver sit bevis.

## Startprompt til koordinatoren

> Du er arkitekt for Ash & Iron. Læs projektets AGENTS.md, det seneste lokale checkpoint og GR-01. Brug den version jeg faktisk har i arbejdsmappen. Afstem de eksisterende AI-opgaver med denne plan. Vælg første ubeståede kriterium på vejen til en spilbar kamp, to taktisk forskellige helte og styrbare storslag. Giv den relevante agent ét kort, det relevante udsnit af koden og et fælles testbevis. Gennemfør, test og gem checkpoint, før du starter næste afhængige opgave. Respektér lokale produktvalg, kvotegrænsen, original art direction og fair indtjening uden reklamepauser. Rapportér, hvad spilleren nu kan gøre, hvad der faktisk blev målt og hvilket kort der er klar bagefter.

## Projektkilder

- Repoets arbejdsgang og allerede tildelte opgaver. [AGENTS.md](https://github.com/TmnLuckyDev/fantasy-rts/blob/d2362d48db88636f70ef0cadbca3e608cc2c10f1/AGENTS.md) · [Backlog](https://github.com/TmnLuckyDev/fantasy-rts/blob/d2362d48db88636f70ef0cadbca3e608cc2c10f1/docs/team/backlog.md) · [Checkpoint](https://github.com/TmnLuckyDev/fantasy-rts/blob/d2362d48db88636f70ef0cadbca3e608cc2c10f1/docs/team/checkpoint.md)
- Første kamp, mobilprøver og art direction. [AI-009](https://github.com/TmnLuckyDev/fantasy-rts/blob/d2362d48db88636f70ef0cadbca3e608cc2c10f1/docs/team/ai-009-first-slice-rules.md) · [AI-005](https://github.com/TmnLuckyDev/fantasy-rts/blob/d2362d48db88636f70ef0cadbca3e608cc2c10f1/docs/team/ai-005-mobile-validation.md) · [AI-003](https://github.com/TmnLuckyDev/fantasy-rts/blob/d2362d48db88636f70ef0cadbca3e608cc2c10f1/docs/team/ai-003-mobile-product-direction.md)
- Ash & Irons eksisterende helte og de regler, der allerede er testet. [Helteregler](https://github.com/TmnLuckyDev/fantasy-rts/blob/d2362d48db88636f70ef0cadbca3e608cc2c10f1/src/shared/heroes.ts) · [Helte, XP og genindsættelse](https://github.com/TmnLuckyDev/fantasy-rts/blob/d2362d48db88636f70ef0cadbca3e608cc2c10f1/tests/heroes.test.ts) · [Aktive evner](https://github.com/TmnLuckyDev/fantasy-rts/blob/d2362d48db88636f70ef0cadbca3e608cc2c10f1/tests/hero-abilities.test.ts)
