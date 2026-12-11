# Ash & Iron · slutmål og restarbejde

Dette er koordinatorens statuskort pr. 2026-12-11. Backloggen er fortsat den autoritative opgaveliste; dette dokument beskriver rækkefølgen og det produkt, som opgaverne tilsammen skal levere.

## Status nu

- **Færdige:** 88 backloglinjer er markeret Done, herunder den første Unity-match, glidende bevægelse, PC- og mobil-input, gruppekommandoer, byggeri/placering, scout/explore, ranged combat, save-model, match-settings, map-data/-loader og scale-lab S1-S5.
- **I gang:** AI-004, AI-010, AI-013, AI-016, AI-017, AI-018, AI-020, AI-021, AI-043, AI-093 trin 4, AI-135, AI-144, AI-147 samt AI-130b..i i staging. De vigtigste aktive spor er computerens økonomi/bølger, skirmish-map i Runtime, Orc/difficulty-menuen og progression.
- **Klar men ikke startet:** AI-100a (frame-/positions-telemetri og Pixel 3-måling).
- **Blokeret eller kræver brugerbevis:** AI-011 og AI-063 kræver fysisk Pixel 3; AI-050 og AI-055 kræver nye menneskelige spillere; AI-043's props kræver tilladelse til de angivne Phaser-filer; AI-158 kræver et eksplicit go før URP-migration i hovedprojektet.
- **Tilbage i backloggen:** de resterende parity-, HUD-, save/recovery-, progression-, hero-, map- og skala-kort. De er ikke fejlmeldinger; de er endnu ikke implementeret eller gate-testet.

## Afhængighedskort

```text
AI-135 computerøkonomi og bølger ─┐
AI-144 map-præsentation/selector ─┼─> AI-145 C-SKIRM gate ─> bruger vælger PLAY-default
AI-147 angreb på workers ─────────┘             │
                                               v
AI-130b..i Town Hall L1-5 + research ─────> AI-130j/k Runtime upgrades + hero lock
                                               │
AI-148 building attack FX + AI-146 HUD tekst ─┘
                                               v
AI-096 C-RACE (Orc/difficulty) ────────────> samlet race/difficulty-kandidat
                                               │
AI-103 save/resume journey + AI-104 back-stack + AI-062 rematch
                                               v
AI-046 art gate + AI-055 fun/usability gate + AI-063 fysisk telefon
                                               v
AI-157 scale phone gate ─> AI-158 URP i hovedprojekt ─> AI-159 skirmish på scale core
```

Parallelle kvalitetskort: AI-041/044/045/046 (original Ash & Iron-art og HUD), AI-049/078/109/125/126 (læselighed og shortcuts), AI-053/054 (combat feedback), AI-100a/111 (stutter/performance), AI-107/112 (førstegangsoplevelse) og AI-152/153/155/156 (scale-lab).

## Hvad vi ender med

1. **Et fuldt solo-skirmish:** spilleren vælger Human eller Orc, map, sværhedsgrad og startregler. Ashford Crossing Classic er første komplette map; senere maps har ruter, risiko og expansion.
2. **Den kendte Ash & Iron-loop:** gather → byg → recruit → scout/explore → gruppeordrer → kamp mod en computer, der samler ressourcer, producerer voksende bølger og forsvarer sin base → ødelæg fjendens Hall → tydelig Victory/Defeat og rematch.
3. **Meningsfuld progression:** Town Hall L1-L5, Blacksmith-forskning, byggelåse, helte fra L3 og flere unit-roller med counterplay. Progression kan slås til/fra i settings, så den første skirmish-gate kan måles separat.
4. **RTS-input der føles naturligt:** PC venstreklik/drag vælger, højreklik giver move/attack/gather; mobil tap vælger/ordrer, drag box-selects, to fingre panorerer og pinch zoomer. Marker, attack-facing, sværdslag, pile, hit-flash, dødsfeedback og HUD-toast forklarer handlingerne.
5. **Original, læselig presentation:** malede Ash & Iron-materialer, tydelige Human/Orc-silhuetter, framed mobil-HUD, resource/production/army shortcuts, minimap/fog, building damage/destruction og lyd med taktisk betydning. Warcraft III bruges kun som læsbarhedsreference.
6. **Robust produkt:** save/resume og backup-slot, corrupt-save/overwrite-håndtering, rematch, settings og system-back uden at falde igennem til battlefield. WebGL er testbar lokalt og Phaser/Render bevares.
7. **Telefon- og skala-gate:** performance måles på den ældste måltelefon, først på scale-lab og derefter i hovedprojektet. Først når AI-157 er godkendt, flyttes hovedprojektet til URP og den store skala-adapter.

## Næste rækkefølge

1. Færdiggør AI-144 og AI-135 i hver sin writer-kæde, og land AI-147.
2. Kør AI-145 C-SKIRM-gaten på en frisk samlet kandidat; ændr ikke PLAY-default uden brugerens ja.
3. Land AI-148/146 og AI-093 trin 4, derefter AI-096 race/difficulty-kandidaten.
4. Færdiggør AI-130b..k og bind progressionen til Runtime-settings.
5. Luk save/recovery- og HUD-parity-kortene, derefter art/fun-gates og fysisk telefonbevis.
6. Kør AI-157 før AI-158/159. Hold scale-lab og hovedprojektets Runtime/Simulation-writer locks adskilt.

Hver milepæl skal have et checkpoint med ID, status, filer, checks, blocker og én eksakt næste handling. Ved 90% quota stoppes nye dispatches, og alle aktive roller skriver checkpoint.
