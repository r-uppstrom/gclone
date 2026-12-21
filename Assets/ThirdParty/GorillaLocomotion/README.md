# GorillaLocomotion

Rörelsesystemet från Gorilla Tag, släppt som öppen källkod av Another Axiom.

- Källa: https://github.com/Another-Axiom/GorillaLocomotion
- Licens: MIT (se LICENSE.txt)

## Våra ändringar

Alla ändringar i Player.cs är märkta med `gclone:` i koden.

- Förutsägelsen av när handen träffar marken använder `Physics.gravity`
  i stället för hårdkodat 9.8, så att den följer `GravitySettings`.
