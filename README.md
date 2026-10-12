# Eki – satirisk svensk action-prototyp (Unity 6 + URP)

En spelbar, klippbar scen: en gata med korsning, fiender (röda kapslar), killstreaks som ringer in via mobilen, och förberedelse för streamer-events.

All egen kod ligger i `Assets/_Game/`:

| Mapp | Innehåll |
|---|---|
| `Scripts/Core` | Hälsa, hitboxar, skott (hitscan), lag, händelser, poäng |
| `Scripts/Player` | Vapen, respawn, kameralägen (TPS/FPS) |
| `Scripts/AI` | Fiender, allierade, fiende-spawner |
| `Scripts/Killstreaks` | `KillstreakDefinition` (ScriptableObject), basklassen `KillstreakEffect` och de tre effekterna |
| `Scripts/Phone` | Mobil-UI:t |
| `Scripts/Events` | `IExternalEventSource`, `EventRouter`, `DebugEventSource` |
| `Scripts/UI` | HUD, minimap, killfeed, popups |
| `Editor` | `Tools/Build Prototype Scene` |
| `ScriptableObjects`, `Prefabs`, `Materials`, `Scenes` | Skapas av scenbyggaren |

---

## Engångsinstallation (steg för steg)

### 1. Skapa Unity-projektet
1. Öppna **Unity Hub** → **New project**.
2. Välj editor **Unity 6** (6000.x).
3. Välj mallen **Universal 3D** (URP).
4. Döp projektet till `EkiGame`, välj en mapp och klicka **Create project**.

### 2. Installera paket
I Unity: **Window → Package Manager**. Välj **Unity Registry** i listan till vänster och installera (om de inte redan finns):
- **Cinemachine** (version 3.x)
- **AI Navigation**
- **Input System**. Om Unity frågar om att aktivera det nya input-systemet, klicka **Yes**. Unity startar då om.

### 3. Importera Starter Assets
1. Lägg till **Starter Assets: Character Controllers | URP** (gratis, Unity 6-versionen) från Asset Store till *My Assets*.
2. I Package Manager: välj **My Assets** → Starter Assets → **Download** → **Import** → **Import** igen i fönstret som dyker upp.
3. Om den frågar om att installera beroenden: klicka ja.

> Viktigt: Starter Assets måste vara versionen för **Cinemachine 3**. Om du får kompileringsfel som nämner `Cinemachine` i `ThirdPersonController.cs`, har du en äldre version. Säg till så hjälper jag dig.

### 4. Koppla projektet till det här repot
Stäng Unity. Öppna en terminal (eller Git Bash på Windows) i projektmappen `EkiGame` och kör:

```bash
git init
git remote add origin https://github.com/jonaspabidi-art/Eki-sushi.git
git fetch origin claude/swedish-action-game-prototype-x35xey
git checkout -b claude/swedish-action-game-prototype-x35xey --track origin/claude/swedish-action-game-prototype-x35xey
```

Nu finns `Assets/_Game`, `.gitignore` och den här README:n i projektet.

### 5. Bygg scenen
1. Öppna projektet i Unity igen och vänta tills det har kompilerat klart (snurran nere till höger).
2. Välj **Tools → Build Prototype Scene** i menyn högst upp.
3. Klicka **Don't Save** eller **Save** om Unity frågar om den öppna scenen.
4. Scenen öppnas: `Assets/_Game/Scenes/Prototype.unity`. Tryck **Play**.
5. Klicka i Game-fönstret så att musen fångas.

### 6. (Valfritt) Committa resten av projektet
```bash
git add -A
git commit -m "Lägg till Unity-projektfiler"
git push -u origin claude/swedish-action-game-prototype-x35xey
```

---

## Kontroller

| Tangent | Funktion |
|---|---|
| WASD, Shift, Space | Gå, springa, hoppa (Starter Assets) |
| Mus | Titta |
| Vänsterklick | Skjuta (håll inne = automateld) |
| Högerklick | Sikta. TPS: zoom närmare axeln. FPS: sikta ner i kornet (ADS). Mindre spridning. |
| R | Ladda om |
| V | Växla tredjeperson / förstaperson (sparas mellan rundor) |
| Tab | Mobilen: klicka på en upplåst kontakt för att ringa |
| 1 / 2 / 3 | Debug: simulerad donation på 20 / 50 / 100 kr som triggar en killstreak |

**Regler:** Headshots gör dubbel skada och ger +150 poäng (vanlig kill +100). Din streak nollställs när du dör. Varje kontakt kan ringas en gång per streak. Laget som först når 30 kills vinner, sedan startar en ny runda.

---

## Så ändrar du saker (utan kod)

### Döpa om eller ändra en killstreak
Öppna `Assets/_Game/ScriptableObjects/`, klicka på t.ex. `KS_Snitchen` och ändra i Inspector:
- **Display Name**: visas i notiser ("Ring snitchen")
- **Code Word**: visas i mobilen och killfeeden ("Snitchen")
- **Kills Required**, **Duration**, **Description**
- **Call Sound** / **Activate Sound**: dra in en egen ljudfil (tomt = placeholder-ljud)

Scenbyggaren skriver aldrig över dessa filer.

### Lägga till en ny killstreak
1. Högerklicka i `ScriptableObjects` → **Create → Game → Killstreak**.
2. Fyll i fälten och dra in en effekt-prefab i **Effect Prefab**. Du kan återanvända en befintlig, t.ex. en UAV som varar 60 sekunder.
3. Markera `_Game` i scenen (Hierarchy) → komponenten **Killstreak Manager** → lägg till den nya i listan **Killstreaks**. Alternativt: kör **Tools → Build Prototype Scene** igen, som hittar alla killstreaks automatiskt.

### Ny sorts effekt (kräver kod)
Skapa en klass som ärver från `KillstreakEffect` och skriv beteendet i `Run()`. Se `UavEffect.cs`, som bara är några rader. Lägg komponenten på en tom prefab.

### Donationsregler
`_Game → ExternalEvents → Event Router → Rules`: vilken eventtyp och minsta belopp som triggar vilken killstreak. Tangenterna och beloppen ställs in på **Debug Event Source**.

### Övrigt
- Antal fiender, namn, respawn-tid: **Enemy Spawner** på `_Game`.
- Poänggräns: **Team Score Manager → Score To Win**.
- Vapen (skada, spridning, magasin): **Player Shooter** på `Player`.
- Kamera (FOV, zoom, avstånd): **Camera Mode Controller** på `Player`.

---

## Bra att veta
- **Scenen skrivs över** varje gång du kör *Build Prototype Scene*. Prefabs, material och killstreaks behålls. **Tools → Rebuild Prototype Prefabs** tvingar fram nya prefabs.
- **Prestanda:** primitiver, en sol med hårda skuggor, 4 punktljus utan skuggor, ingen post-processing, minimap i 256×256. Om det laggar: markera `Sun` och sätt **Shadow Type** till *No Shadows*.
- **Lager** som skapas automatiskt: `Player`, `PlayerBody` (göms i FPS), `Viewmodel`, `MinimapIcon`, `Bots`.

## Felsökning
| Problem | Lösning |
|---|---|
| Rosa material | Projektet använder inte URP. Kontrollera **Edit → Project Settings → Graphics** att en URP-asset är vald. Kör sedan byggaren igen. |
| Fienderna står still | NavMesh saknas. Markera `Environment` → **NavMeshSurface → Bake**. |
| Kan inte klicka i mobilen | Kontrollera att `EventSystem` har **Input System UI Input Module** och att Actions Asset inte är tomt (klicka *Assign default actions* om knappen finns). |
| Kameran går igenom husväggar | Markera `TPS Camera` → *Third Person Follow* → bocka i **Avoid Obstacles**. |
| Varning om "AvoidObstacles" i Console | Annan Cinemachine-version än väntat. Ställ in enligt raden ovan. |
