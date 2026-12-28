# Overglass

**Lägg ett fönster ovanpå allt – genomskinligt och klickbart igenom.** Titta på en film, en stream eller ett möte i ett hörn medan du jobbar eller spelar.

Gratis och öppen källkod från [pingback](https://pingback.se/tools/). Ett litet Windows-program (ca 125 kB), ingen installation, inga administratörsrättigheter och inget som skickas någonstans. Längst ner i inställningarna finns en rad om pingback, i övrigt ingen reklam.

![Overglass inställningar](docs/skarmbild.png)

## Vad den gör

- **Fäst ovanpå** – vilket fönster som helst ligger kvar överst, även när du klickar i andra program.
- **Genomskinlighet** – 10–100 %, så att du ser det du jobbar med genom filmen.
- **Klicka igenom** – musen går rakt igenom fönstret till det som ligger under. Perfekt när du spelar.
- **Hörn** – ett kortkommando lägger fönstret i ett hörn i lagom storlek; tryck igen för nästa hörn och till sist tillbaka dit det var.
- **Dölj/visa** och **spela/pausa** utan att lämna spelet.
- **Öppna i hörnfönster** – YouTube, Netflix, Twitch, SVT Play eller vilken adress som helst öppnas som ett eget, rent fönster i Microsoft Edge och läggs direkt i hörnet.

## Kortkommandon

Alla börjar med **Ctrl+Skift+Alt** (valt för att inte krocka med AltGr-tecken som @, { och \ på svenska tangentbord).

| + | Gör |
|---|---|
| `T` | Fäst / lossa fönstret du är i |
| `1`–`9`, `0` | Synlighet 10–90 %, `0` = helt synlig |
| `PgUp` / `PgDn` | Mer / mindre synlig |
| `K` | Klicka igenom på / av |
| `H` | Nästa hörn (och tillbaka) |
| `D` | Dölj / visa fästa fönster |
| `Mellanslag` | Spela / pausa (mediaknappen) |

## Bra att veta

- **Netflix och annan kopieringsskyddad film** spelas av webbläsaren, inte av Overglass. Overglass styr bara fönstret – det läser aldrig bilden – så inget kopieringsskydd kringgås.
- **Spel** måste köras i *fönster utan kant* (borderless). Spel i exklusiv helskärm täcker allt annat.
- **Program som körs som administratör** kan bara styras om Overglass också körs som administratör (en regel i Windows).
- Om Overglass skulle avslutas oväntat återställs fönstren nästa gång programmet startar.

## Använd

1. Ladda ner `Overglass.exe` från [senaste versionen](https://github.com/pingback-se/overglass/releases/latest) och dubbelklicka. Den lägger sig som en ikon nere vid klockan.
   Filen är ännu inte kodsignerad, så Windows SmartScreen varnar. Är du osäker: kör inte programmet, utan vänta på en signerad version. Datorer med **Smart App Control** påslaget släpper inte igenom osignerade program alls – vänta då på den signerade versionen.
2. Gå till fönstret du vill ha ovanpå och tryck **Ctrl+Skift+Alt+T**, sedan **H** för hörnet och en siffra för genomskinligheten.

## Bygg själv

Kräver bara Windows (C#-kompilatorn som följer med .NET Framework 4.8):

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Självtest: `dist\Overglass.exe --prov resultat.txt` startar ett provfönster, fäster det, provar allt och kontrollerar att fönstret lämnas tillbaka exakt som det var.

## Code signing policy

Se [CODE_SIGNING.md](CODE_SIGNING.md).

## In English

Overglass keeps any window on top – with adjustable transparency and click-through – so you can watch a video, stream or meeting in a corner while you work or play. Shortcuts: **Ctrl+Shift+Alt** + `T` pin, `1`–`0` visibility, `K` click-through, `H` corners, `D` hide, `Space` play/pause. Copy-protected video (Netflix etc.) is played by the browser; Overglass only moves and fades the window and never reads its content. Free, MIT licensed, no telemetry.

## Licens

MIT © 2026 pingback