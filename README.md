# AMS2 Voice Kick

[Português](README.pt-BR.md) · Part of [AMS2 ideas for Reiza](https://github.com/GabrielForchesatto/ams2-ideas-for-reiza)

Kicks a driver from an Automobilista 2 dedicated server by voice command: the chosen phrase and the driver's name.

> **It only works with a dedicated server that you host** (*Automobilista 2 - Dedicated Server*, on Steam). It does not work in lobbies created from the game's menu, nor on someone else's server: the kick is done by an addon that runs inside the server.

Commands and interface are in Brazilian Portuguese.

## What it solves

Kicking a driver during the race means opening the lobby menu. With this program, the organiser does it by voice, without letting go of the wheel.

## Features

| Feature | Description |
|---|---|
| **Voice command** | Recognised on the PC itself, without internet |
| **Configurable phrase** | "Claude, expulsar" (Claude, kick) is the default and can be changed |
| **Only names in the lobby** | The vocabulary is built from the current driver list, and only the full phrase triggers the kick |
| **How to say each nickname** | The program splits nicknames into words, reads numbers as words and accepts aliases |
| **Recordings of your own voice** | For nicknames the speech model does not know, with three recordings per name |
| **Protected names** | Whoever is in `protegidos`, in `config.ini`, cannot be kicked. The list starts empty |
| **Lua addon** | Receives the request through a text file, checks number and name, kicks and answers |

In the self-test, with a synthetic voice and 32 invented nicknames, it decided right in 49 of 51 sentences, with and without background noise, and never kicked the wrong person. The two misses were the same nickname, "trovik", which the speech model does not know.

## Choose your own phrase

The phrase is a **word that calls the program** plus a **verb**, followed by the driver's name. Both are in `config.ini`, and each accepts several options separated by commas:

```ini
ativacao=direção
verbos=remover, tirar
```

With this, the phrase becomes "Direção, remover Lobo Azul". The self-test with this phrase gave the same result: 49 of 51.

- Each part is a single word, and it must exist in the Portuguese speech model. A word it does not know is ignored, and the window shows a warning.
- Choose words that nobody says all the time in the race chat.
- After changing the file, press **Recarregar configuração** (reload settings) in the window.

## Not every nickname works right away

Names made of common words ("Lobo Azul", "Carla Nogueira") work from the start. Invented words, numbers, symbols and foreign names may not. In a real lobby, 6 of the 15 nicknames were not recognised without adjustment.

The driver list shows this before the race: the **Como falar** (how to say it) column has what to say for each one, and those that need help appear in yellow. There are two ways to solve it:

1. **Train it with your voice**: click **Gravar minha voz** (record my voice) and say the name three times. From then on the program compares what you say with the recordings.
2. **Give it an alias** in `config.ini`, under `[apelidos]`: `bravo = xX_Br4b0`. You say "bravo".

Training does not solve every case. In the self-test, "trovik" kept failing even after being recorded; for a name like this, use an alias. Training has been tested only with a synthetic voice, not in a race. Record with the same microphone used in the race.

The screen below is the version inside [AMS2 Hub](https://github.com/GabrielForchesatto/ams2-hub); this separate program has the same list in a simpler window. The second column is what to say: "xX_Br4b0_Xx" has the alias "bravo". The organiser cannot be kicked, and **Gravar minha voz** starts the training.

![List of invented drivers and how to say each name](docs/img/tela-no-hub.png)

## Suggestions for the base game

1. Voice or wheel-button commands for the organiser: kick, warn, restart, next session.
2. A quick organiser menu that works on the wheel's d-pad, without leaving the cockpit view.
3. Temporary bans in the Lua API. After `KickMember` the driver can come right back, and a timed ban was found only in the HTTP API.
4. A documented way for a Lua addon to talk to an outside program, so nobody has to exchange text files.

## Before you start: the dedicated server

The dedicated server is a separate application from the game. With only Automobilista 2 installed, the folders used here do not exist.

1. In Steam, open the **Library**, switch **Games** to **Tools** in the list filter, search for **Automobilista 2 - Dedicated Server** and install it. It takes about 16 MB.
2. To open its folder, right-click the name and choose **Manage › Browse local files**. The default is `C:\Program Files (x86)\Steam\steamapps\common\Automobilista 2 - Dedicated Server`.
3. It comes without a configuration file. Copy `config_sample\server_game_controlled.cfg` to the main folder and rename it to `server.cfg`. In that sample the track is chosen in the lobby; in `server_rotate_events.cfg`, the server chooses it.

## Download

In [Releases](https://github.com/GabrielForchesatto/ams2-voice-kick/releases/latest):

- `AMS2VozExpulsar-1.0.1.zip`: ready to use, with the speech model and the addon. Recommended.
- `AMS2VozExpulsar.exe`: the program only. It needs the `modelo` folder and the DLLs from the zip next to it.
- `Source code (zip)`: the whole project.

Windows 10 or 11. The .exe is not signed, so SmartScreen may warn on first run: **More info › Run anyway**.

## First use

1. Copy `lua\voz_expulsar` to the server's `lua` folder and create the folder `lua_output\voz_expulsar`.
2. In `server.cfg`: `enableLuaApi : true` and add `"voz_expulsar"` to `luaApiAddons`. Restart the server.
3. Open `AMS2VozExpulsar.exe`. The icon stays near the clock; double-click it for the window. On first run it creates `config.ini`: check the server folder there and add your own name to `protegidos`, so that you are not kicked by mistake.
4. Type "claude expulsar" and a name in **Simular frase** to test. That does not kick anyone.

## Samples

- [`amostras/lobby-falso.ps1`](amostras/lobby-falso.ps1): plays the server's part with invented drivers and answers the kick requests. Point `pasta_servidor` in `config.ini` to `amostras\servidor`.
- [`amostras/config.exemplo.ini`](amostras/config.exemplo.ini): settings with aliases and a protected name.

## Build and test

```powershell
.\tools\compilar.ps1
.\AMS2VozExpulsar.exe --teste
```

It uses the C# compiler that comes with Windows. The test needs the `modelo` folder and the DLLs next to the .exe, and the Microsoft Maria voice. Get them from the Release zip, or from [Vosk](https://github.com/alphacep/vosk-api/releases/tag/v0.3.45) and its [models](https://alphacephei.com/vosk/models).

## Good to know

- Used in a real race: the first kick by voice worked on 20 December 2026.
- There is no confirmation step: the driver leaves as soon as the name is recognised.
- Nothing you say leaves the PC. Your recordings stay in the `vozes` folder.

## Licence

[MIT](LICENSE). Community project, not affiliated with Reiza Studios. Automobilista 2 and its trademarks belong to their owners. Vosk and its model have their own licences: see [AVISOS-DE-TERCEIROS.txt](AVISOS-DE-TERCEIROS.txt).
