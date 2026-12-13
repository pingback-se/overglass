# Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).
*(Gäller när ansökan hos SignPath Foundation är godkänd. Tills dess släpps osignerade byggen, tydligt märkta som osignerade.)*

## Hur en release blir till

1. All källkod finns i det här förrådet. Inget binärt läggs in för hand.
2. GitHub Actions (`.github/workflows/build.yml`) bygger `Overglass.exe` från en tagg (`v*`) med `build.ps1` och kör självtestet.
3. Bygget skickas till SignPath för signering. En godkännare måste godkänna varje signering manuellt.
4. Den signerade filen och dess SHA-256 läggs upp som GitHub-release. Tills signeringen är godkänd släpps osignerade byggen på samma sätt, tydligt märkta som osignerade.

## Roller

| Roll | Vem |
|---|---|
| Författare (committers) | pingback – [@Squid84](https://github.com/Squid84), medlem i organisationen [pingback-se](https://github.com/pingback-se) |
| Granskare (reviewers) | pingback – @Squid84 |
| Godkännare (approvers) | pingback – @Squid84 |

Bidrag från andra granskas innan de slås ihop.

## Integritet / Privacy

Overglass skickar ingen information till några nätverkssystem. Programmet ändrar bara läge, storlek och genomskinlighet på fönster som användaren själv väljer, och läser aldrig deras innehåll. Den enda åtgärd som rör nätet är att Microsoft Edge (eller Chrome) startas med en adress när användaren själv väljer "Öppna i hörnfönster". Ingen telemetri, ingen statistik, inga uppdateringskontroller.

This program will not transfer any information to other networked systems. It only changes the position, size and transparency of windows the user selects and never reads their content. The only network-related action is launching Microsoft Edge (or Chrome) with an address when the user chooses "Open in corner window".