# Måleplan for jævn afvikling og store slag

Dette er arkitektens **foreslåede arbejdsmål** for den udvidede kamp. Registrér de gældende lokale mål i GR-04 før første måling. Pixel 3 på Android 12 er den fysiske baseline i AI-011. Det faste tick i AI-009 er 20 Hz. Den første lille referencekamps befolkningsloft hører til dens eget regelsæt. Store slag har både en belastningsscene og et særskilt spilbart skirmish.

## To skalaspor (AI-150, 2026-12-07)

| Spor | Mål | Platform og bevis | Budget |
|---|---|---|---|
| **A · Mindre kamp på Pixel 3** | S1–S3 nedenfor, op til 100 mod 100, i den almindelige Unity-kamp og skirmish på den indbyggede renderpipeline | Fysisk Pixel 3, Android 12, native APK (AI-011, AI-031, AI-063). Afventer telefonen | [AI-024](../docs/team/ai-024-measurement-budget.md), uændret |
| **B · 1.000 enheder** | 1.000 levende, aktive og samtidigt synlige enheder i alt via trappen L64, L200, L500 og L1000 | Først skalalaboratoriet (`unity/ScaleLab/`, URP, VAT, Flow Fields) som Unity Web-build i telefonens browser på LAN. Resultater mærkes **browser på telefon, ikke native**. Native Android/iOS er valgfrit og senere | [AI-150 afsnit 2.15](../docs/team/ai-150-scale-architecture.md#215-target-phones-and-budgets-recorded-before-measurement) |

Tabellerne nedenfor gælder spor A. Spor B har egne vinduer, egne tætheder og eget budget i AI-150. Kort fortalt er målene:

- **Mellemklasse (MID, første godkendelsesplatform):** p95 højst 35 ms, p99 højst 50 ms og længste frame højst 100 ms.
- **Høj profil (HIGH):** p95 højst 18 ms.
- **Fælles krav:** 20 ticks/s inden for 1 %, berøring til kvittering højst 100 ms ved p95, wasm-hukommelse højst 512 MiB og ingen genindlæsning af fanen i 20 minutter.
- **Gentagelser:** tre kolde gentagelser og en varm kørsel ved den hævdede størrelse, som alle skal bestå. Et skift i tilstandshashen mellem desktopbrowser og telefon gør kørslen ugyldig.

Status for telefonen er **Afventer fysisk test**, indtil brugeren har sendt eksporten fra sin egen telefon. Fuld indholdsproduktion begynder først efter AI-157.

## Hvad betyder et stort slag? (spor A)

| Trin | Aktive kampenheder på hver side | Foreslået tæt udsnit ved gameplayzoom |
|---|---:|---|
| S1 | 32 mod 32 | Samtidig mindst 32 synlige og 16 i kamp i alt |
| S2 | 64 mod 64 | Samtidig mindst 64 synlige og 32 i kamp i alt |
| S3 | 100 mod 100 | Samtidig mindst 100 synlige og 60 i kamp i alt |

En aktiv kampenhed er en levende, kommanderbar soldat eller helt, der er med i simulationen. En synlig enhed er både synlig for spilleren efter fogreglerne og inde i kameraets udsnit. En enhed i kamp har udført eller er i gang med et gyldigt angreb i det seneste simulerede sekund. Log alle tre tal under optagelsen. Brug kameraets aftalte gameplayzoom og de samme valgte grafikindstillinger. Hvis den krævede tætte visning er urealistisk på et portrætkort, dokumenteres det som et designfund.

Mål en passage, en fælles angrebsordre, en helteevne, en kamerapanorering og en tilbagetrækning. Brug en reproducerbar tæt sekvens med de angivne belastningstal i samlet mindst 30 sekunder per gentagelse, eventuelt fordelt på flere kampe fra samme start. Opsætning og genstart markeres særskilt. Behold de rå optællinger, så en tidligt udslettet hær ikke giver et kunstigt godt resultat. Mål fem minutters kold tæt kamp efter AI-005 og mindst 20 minutters gentaget kamp for varme og hukommelse. Kør tre sammenlignelige gentagelser ved den højeste størrelse, som skal godkendes. De mindre størrelser bruges til at finde grænsen.

## Hvad betyder smooth? (spor A; spor B i AI-150)

| Egenskab | Foreslået mål | Kontrol |
|---|---|---|
| Jævn visning | Sigt efter 30 FPS på Pixel 3. p95 højst 35 ms, p99 højst 50 ms, største frame under aktiv kamp højst 100 ms. | Mål tiden mellem viste frames i en release-lignende build. Angiv målemetoden og eventuelle begrænsninger. Vis p50/p95/p99 og den længste frame for hver kørsel og den tætte sekvens særskilt. |
| Stabil simulation | Ved normal hastighed og aktiv kamp holder simulationen 20 ticks pr. sekund inden for 1 % over fem minutter. | Sammenhold mindst 5.940 og højst 6.060 fuldførte ticks med 300 sekunders aktiv vægtid. Undersøg stigende efterslæb. Log også pause og stop ved slutresultat. |
| Ordrerespons | Mindst 95 % af 30 tilsigtede gyldige tryk får første synlige kvittering inden for 100 ms. Scriptede panoreringer og pinch giver nul utilsigtede ordrer. | Mål fra berøring til vist kvittering, og registrér separat hvornår simulationen udfører ordren. Brug fysisk optagelse med tilstrækkelig tidsopløsning eller kalibrerede tidsstempler. Markér estimatets usikkerhed. |
| Hukommelse og varme | Ingen OS-afslutning eller tab af styring. Foreløbig grænse for vedvarende vækst er 10 % i proceshukommelse efter tre identiske kamp- og returcyklusser fra opvarmet udgangspunkt. Framebudgettet gælder også til sidst i den varme kørsel. | Mål peak og proces-PSS ved samme stabile scene og antal enheder efter hver cyklus. Gem temperaturstatus, profilerede GC-hændelser og ladestatus. Fastlæg et absolut loft fra GR-04's baselinemåling. |
| Visuel læsbarhed | Egen helt, truende effekt og valgt gruppe er aflæselige ved samme zoom og grafikprofil, som bruges i testen. | Tag et billede eller klip fra samme seed i en separat optagelse. Kontrollér at overgangen til billigere animation eller færre effekter stadig viser de taktiske oplysninger. |

Gem APK-hash, telefon/OS, buildkonfiguration, bane, seed, zoom, opløsning, grafikniveau, antal aktive/synlige/kæmpende og rå målinger. Hold højopløselig video og detaljeret profiler slået fra under tidsaccept. Brug en separat kørsel med samme indhold til fejlsøgning eller video. Menuskift, start og indlæsning får egne markører. Første kast af en evne i kamp tæller med, også når det udløser en dyr engangsoperation.

**To særskilte resultater** (gælder begge spor). SL-05 viser, hvor mange enheder spilleren og AI'en kan producere og føre efter normale regler. SL-06 viser, hvor mange enheder en bestemt telefon faktisk afvikler med de aftalte mål. En ekstern påstand om kampstørrelse skal kunne støttes af begge resultater for samme build og regelsæt.
