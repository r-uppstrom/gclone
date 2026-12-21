# gclone

Ett VR-spel för **Meta Quest 3**, byggt i **Unity 2022.3**.
Man tar sig fram genom att trycka ifrån med händerna, med samma rörelsesystem som
i Gorilla Tag ([GorillaLocomotion](https://github.com/Another-Axiom/GorillaLocomotion), MIT-licens).

## Kom igång

1. Öppna projektmappen i **Unity Hub** (Add → välj den här mappen). Använd Unity **2022.3.37f1**.
2. Installera **Meta Quest Link** på datorn. Ställ in den som aktiv OpenXR-runtime
   (Link-appen → Inställningar → Allmänt).
3. Koppla in Questen med USB-C och starta **Quest Link** i headsetet.
4. Öppna scenen `Assets/_Game/Scenes/TestBana.unity` och tryck **Play**.

## Hur vi jobbar med git

- `main` innehåller alltid en version som fungerar.
- Varje ny grej görs i en egen branch: `feature/<namn>`, till exempel `feature/ny-bana`.
- Spara ofta med små commits som förklarar vad som ändrats.
- När featuren är klar och testad: gör en Pull Request på GitHub och merga in i `main`.

## Mappstruktur

```
Assets/_Game/            Allt vi gör själva
  Scripts/               C#-kod
  Scenes/                Banor
  Prefabs/               Färdiga objekt (spelaren m.m.)
  Materials/             Färger och material
Assets/ThirdParty/       Kod från andra (med licenser)
```
