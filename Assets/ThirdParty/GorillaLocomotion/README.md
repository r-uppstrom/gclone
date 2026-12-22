# GorillaLocomotion

Rörelsesystemet från Gorilla Tag, släppt som öppen källkod av Another Axiom.

- Källa: https://github.com/Another-Axiom/GorillaLocomotion
- Licens: MIT (se LICENSE.txt)

## Våra ändringar

Alla ändringar i Player.cs är märkta med `gclone:` i koden.

- Förutsägelsen av när handen träffar marken använder `Physics.gravity`
  i stället för hårdkodat 9.8, så att den följer `GravitySettings`.
- Riktig is: på en yta med `Surface.slipPercentage > 0` kan handen bara
  trycka rakt ut från ytan, inte greppa längs den, och kroppen behåller sin
  glidfart (originalet nollställde farten vid varje handkontakt, så isen
  kändes som vanlig mark). Se `ApplySurfaceGrip`.
- `TeleportTo(position)`: flyttar spelaren och nollställer fart och handminne
  (används vid respawn).
