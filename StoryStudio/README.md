# Story Studio

Makes vertical "In this town..." videos of a bit over a minute. Everything runs on this computer; the internet is only needed for the first download of the models and for posting.

```
wish (or nothing) → premise → script → edit → camera plan → voices → mix → frames → video.mp4 → your approval
```

## Setup on Windows

1. **ffmpeg** on the PATH, and Chrome or Edge.
2. **Language model**: llama.cpp's `llama-server` on port 8080, as for the rest of GUA. The model has to support JSON schemas; llama-server does.
3. **Voices**: Python 3.10 to 3.12. Run `StoryStudio\voice\setup.bat` once, then `StoryStudio\voice\start.bat` each time.
   The first story downloads [VoxCPM2](https://github.com/OpenBMB/VoxCPM) (Apache 2.0, about 8 GB of video memory while it speaks).
4. Start GUA and open `/stories`.

The voice server frees its video memory after each story. If the language model and the voices do not fit on the card together, start `llama-server` with fewer layers on the card.

## The series

Episodes follow each other. After each one the model writes down what happened, what is true by now and which questions are open (`stories/<id>/chapter.json`), and the next episode is written from that. Known people keep their looks and voice. `Examples/long-necks.json` is episode 1.

- The page shows this memory, and you can correct the facts and open questions there.
- A rejected episode never happened: the next one goes on from the one before.
- Untick "Go on with the series" for a story that stands alone.

## Settings

Section `StoryStudio` in `appsettings.json`.

| Setting | Meaning |
| :--- | :--- |
| `LlmUrl`, `LlmModel` | Language model server |
| `VoiceUrl` | Voice server, `http://localhost:8083` |
| `BrowserPath` | Chrome or Edge, if it is not found by itself |
| `Hero` | Looks and voice of the main character, who tells every story |
| `VideosPerDay` | New videos made without being asked, spread over the day. 0 is off |
| `Instagram:AccountId`, `Instagram:AccessToken` | Turns on "Post to Instagram". Keep the token out of git: `dotnet user-secrets` or the variable `StoryStudio__Instagram__AccessToken` |
| `AutoPublish` | Posts to Instagram without waiting for approval |

TikTok's rules do not allow a tool that posts to your own account, so the page copies the caption and opens TikTok's upload page.

## Where to change what

| | |
| :--- | :--- |
| How stories are told | `Writing/Prompts.cs` |
| What the series remembers | `Saga/` |
| What can be drawn | `Models/Vocabulary.cs`, `wwwroot/studio/people.js`, `sets.js` |
| Camera moves, captions | `wwwroot/studio/studio.js` |
| Voices | `voice/server.py` |

A video that failed goes on from its saved `stories/<id>/episode.json`, so you can also edit that file and try again. `Examples/long-necks.json` is a finished episode.
Sounds and music in `wwwroot/studio/sound` were made for this project. three.js is MIT, the Montserrat font OFL.
