"""Local voice server for Story Studio.

  python server.py                    VoxCPM2: expressive, needs about 8 GB of video memory
  python server.py --engine kokoro    Kokoro: small and flat, runs on the processor, for trying things out

POST /speak {"lines": [{"text", "voice", "emotion", "output"}]} writes one wav per line. "voice" describes the speaker in
words. The same description always gives the same voice: its first use records a reference clip in the voices folder.
"""
import argparse
import gc
import hashlib
import json
import threading
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

import soundfile

HERE = Path(__file__).parent
REFERENCE_TEXT = "So, let me tell you what happened that night. You are not going to believe it, but every word of it is true."


class VoxCpm:
    """Designs a voice from its description once, then clones that clip with a different emotion for every line."""

    def __init__(self, model):
        from voxcpm import VoxCPM

        self.model = VoxCPM.from_pretrained(model, load_denoiser=False)
        self.rate = self.model.tts_model.sample_rate

    def speak(self, text, voice, emotion):
        style = f"({emotion})" if emotion else ""
        return self._generate(style + text, reference_wav_path=str(self._reference(voice))), self.rate

    def _reference(self, voice):
        path = HERE / "voices" / f"{hashlib.sha256(voice.encode()).hexdigest()[:16]}.wav"
        if not path.exists():
            path.parent.mkdir(exist_ok=True)
            soundfile.write(path, self._generate(f"({voice}){REFERENCE_TEXT}"), self.rate)
        return path

    def _generate(self, text, **options):
        return self.model.generate(text=text, cfg_value=2.0, inference_timesteps=10, seed=42, **options)


class Kokoro:
    VOICES = {"girl": "af_bella", "woman": "af_heart", "boy": "am_puck", "man": "am_michael"}

    def __init__(self, folder):
        from kokoro_onnx import Kokoro as Model

        self.model = Model(str(Path(folder) / "kokoro.onnx"), str(Path(folder) / "voices.bin"))

    def speak(self, text, voice, emotion):
        words = voice.lower().split()
        name = next((v for k, v in self.VOICES.items() if any(w.startswith(k) for w in words)), "am_michael")
        return self.model.create(text, voice=name, speed=1.12 if name == "am_puck" else 1.0, lang="en-us")


class Aligner:
    """Finds out when each word is said. Without stable-ts the app estimates it from the length of the words."""

    def __init__(self):
        try:
            import stable_whisper

            self.model = stable_whisper.load_model("base.en")
        except ImportError:
            self.model = None

    def words(self, path, text):
        if not self.model:
            return None
        found = [w for s in self.model.align(str(path), text, language="en").segments for w in s.words]
        return [[w.word.strip(), w.start, w.end] for w in found]


class Studio:
    """Loads the models for a story and frees the video memory afterwards, so the language model can use it again."""

    def __init__(self, engine):
        self.engine, self.lock = engine, threading.Lock()

    def speak(self, lines):
        with self.lock:
            try:
                voice, aligner, spoken = self.engine(), Aligner(), []
                for line in lines:
                    samples, rate = voice.speak(line["text"], line["voice"], line.get("emotion", ""))
                    soundfile.write(line["output"], samples, rate)
                    spoken.append({"output": line["output"], "words": aligner.words(line["output"], line["text"])})
                return spoken
            finally:
                voice = aligner = None
                free_memory()


def free_memory():
    gc.collect()
    try:
        import torch

        torch.cuda.empty_cache()
    except ImportError:
        pass


def handler(studio):
    class Handler(BaseHTTPRequestHandler):
        def do_GET(self):
            self.reply(200, {"ready": True})

        def do_POST(self):
            try:
                request = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
                self.reply(200, {"lines": studio.speak(request["lines"])})
            except Exception as error:  # the app shows this message to the person
                self.reply(500, {"error": f"{type(error).__name__}: {error}"})

        def reply(self, status, body):
            data = json.dumps(body).encode()
            self.send_response(status)
            self.send_header("Content-Type", "application/json")
            self.send_header("Content-Length", str(len(data)))
            self.end_headers()
            self.wfile.write(data)

    return Handler


def main():
    options = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    options.add_argument("--engine", choices=["voxcpm", "kokoro"], default="voxcpm")
    options.add_argument("--model", default="openbmb/VoxCPM2", help="VoxCPM2 id or folder")
    options.add_argument("--kokoro-folder", default=str(HERE / "kokoro"), help="holds kokoro.onnx and voices.bin")
    options.add_argument("--port", type=int, default=8083)
    args = options.parse_args()
    engine = (lambda: VoxCpm(args.model)) if args.engine == "voxcpm" else (lambda: Kokoro(args.kokoro_folder))
    print(f"Voice server ({args.engine}) on http://localhost:{args.port}")
    ThreadingHTTPServer(("127.0.0.1", args.port), handler(Studio(engine))).serve_forever()


if __name__ == "__main__":
    main()
