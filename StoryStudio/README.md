# Story Studio

Makes vertical "In this town..." videos of a bit over a minute. Everything runs on this computer; the internet is only needed for the first download of the models and for posting.

```
wish (or nothing) → premise → script → edit → camera plan → voices → mix → frames → video.mp4 → your approval
```

## Setup on Windows

Open `GUA_Blazor.slnx` in Visual Studio 2026, pick a profile next to the start button, and press F5.
The app downloads what is missing and starts it, and the page shows how far it is. The first start downloads up to 30 GB; later starts work without internet.

| Profile | Where things go | To remove it all |
| :--- | :--- | :--- |
| **Docker** | Programs in the image, models in the volume `gua`. Only `stories` and `sessions` are in the project folder | Delete the container, the image and the volume `gua` in Docker Desktop |
| **http** | `%LOCALAPPDATA%\GUA` | Delete that folder |

Docker needs [Docker Desktop](https://docs.docker.com/desktop/features/gpu/) with WSL 2, an NVIDIA card and a current NVIDIA driver (580 or newer).
WSL gives containers only half of the computer's memory. With 32 GB that is too little for the big model, unless `%USERPROFILE%\.wslconfig` says otherwise (then run `wsl --shutdown` once):

```ini
[wsl2]
memory=24GB
```

A container cannot draw with the card, so filming takes longer there than with the http profile. Without Visual Studio:

```
docker build -t gua .
docker run --gpus all --shm-size 1g -p 127.0.0.1:5168:5168 -v gua:/data -v ./stories:/app/stories -v ./sessions:/app/sessions gua
```

Logs are in the `logs` folder next to the models.

| Computer | Language model | Voices |
| :--- | :--- | :--- |
| Memory and video memory together at least 30 GB | Muse Glimmer 30B | |
| Less | Gemma 4 12B | |
| NVIDIA card with 8 GB or more | | [VoxCPM2](https://github.com/OpenBMB/VoxCPM) |
| Other | | Kokoro, on the processor |

What does not fit on the card runs from memory: Muse Glimmer on an 8 GB card works, but one story can take an hour.
The language model leaves the card after 30 seconds without work, and the voices wait for that, so they never share it.

A server that already runs at `LlmUrl` or `VoiceUrl` is used as it is, and nothing is downloaded for it.

**On other systems** start `llama-server` on port 8080 and `voice/server.py` on 8083 yourself (`pip install voxcpm soundfile stable-ts`, then `python server.py --prepare` once).

**DeepSeek instead of a local model**: faster on a small card, but not free and not offline.
Set `LlmUrl` to `https://api.deepseek.com`, and keep the key out of git: right-click the project, "Manage User Secrets", and write `{ "StoryStudio:LlmApiKey": "..." }`. That works with both profiles.

## The series

Episodes follow each other. After each one the model writes down what happened, what is true by now and which questions are open (`stories/<id>/chapter.json`), and the next episode is written from that. Known people keep their looks and voice. `Examples/long-necks.json` is episode 1.

- The page shows this memory, and you can correct the facts and open questions there.
- A rejected episode never happened: the next one goes on from the one before.
- Untick "Go on with the series" for a story that stands alone.

## Settings

Section `StoryStudio` in `appsettings.json`.

| Setting | Meaning |
| :--- | :--- |
| `AutoSetup` | Install and start what is missing (Windows and Docker). `false` turns it off |
| `SetupFolder` | Where the models and programs go, for example another drive |
| `LlmFile` | A `.gguf` file to use instead of the model the setup picks |
| `LlmUrl`, `LlmModel`, `LlmApiKey` | Language model server |
| `VoiceUrl` | Voice server |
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
| What gets installed | `Setup/Downloads.cs`, `voice/requirements-*.txt`, `../Dockerfile` |

A video that failed goes on from its saved `stories/<id>/episode.json`, so you can also edit that file and try again. `Examples/long-necks.json` is a finished episode.
Sounds and music in `wwwroot/studio/sound` were made for this project. three.js is MIT, the Montserrat font OFL.
