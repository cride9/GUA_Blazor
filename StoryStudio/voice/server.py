"""Local voice server for Story Studio. On Windows the app installs and starts it by itself.

  python server.py --prepare          downloads the models, once
  python server.py                    VoxCPM2: expressive, needs 6 to 8 GB of video memory
  python server.py --engine kokoro    Kokoro: small and flat, runs on the processor. Put its kokoro.onnx and voices.bin into the data folder

POST /speak {"lines": [{"text", "voice", "emotion", "output"}]} writes one wav per line. "voice" describes the speaker in
words. The same description always gives the same voice: its first use records a reference clip in the data folder.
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

    def __init__(self, data):
        from voxcpm import VoxCPM

        self.data = data
        # Without torch.compile: it would take longer than one story's lines, and need a compiler on Windows.
        self.model = VoxCPM.from_pretrained(str(data / "VoxCPM2"), load_denoiser=False, optimize=False)
        self.rate = self.model.tts_model.sample_rate

    @staticmethod
    def prepare(data):
        from huggingface_hub import snapshot_download

        snapshot_download("openbmb/VoxCPM2", local_dir=data / "VoxCPM2")

    def speak(self, text, voice, emotion):
        style = f"({emotion})" if emotion else ""
        return self._generate(style + text, reference_wav_path=str(self._reference(voice))), self.rate

    def _reference(self, voice):
        path = self.data / "voices" / f"{hashlib.sha256(voice.encode()).hexdigest()[:16]}.wav"
        if not path.exists():
            path.parent.mkdir(parents=True, exist_ok=True)
            soundfile.write(path, self._generate(f"({voice}){REFERENCE_TEXT}"), self.rate)
        return path

    def _generate(self, text, **options):
        import torch

        torch.manual_seed(42)  # the same line always sounds the same
        return self.model.generate(text=text, cfg_value=2.0, inference_timesteps=10, **options)


class Kokoro:
    VOICES = {"girl": "af_bella", "woman": "af_heart", "boy": "am_puck", "man": "am_michael"}

    def __init__(self, data):
        from kokoro_onnx import Kokoro as Model

        self.model = Model(str(data / "kokoro.onnx"), str(data / "voices.bin"))

    @staticmethod
    def prepare(data):
        pass

    def speak(self, text, voice, emotion):
        words = voice.lower().split()
        name = next((v for k, v in self.VOICES.items() if any(w.startswith(k) for w in words)), "am_michael")
        return self.model.create(text, voice=name, speed=1.12 if name == "am_puck" else 1.0, lang="en-us")


class Aligner:
    """Finds out when each word is said. It is small enough for the processor, which leaves the card to the voices."""

    def __init__(self, data):
        import stable_whisper

        self.model = stable_whisper.load_model("base.en", device="cpu", download_root=str(data / "whisper"))

    def words(self, path, text):
        found = [w for s in self.model.align(str(path), text, language="en").segments for w in s.words]
        return [[w.word.strip(), w.start, w.end] for w in found]


class Studio:
    """Loads the models for a story and frees the video memory afterwards, so the language model can use it again."""

    def __init__(self, engine, data):
        self.engine, self.data, self.lock = engine, data, threading.Lock()

    def speak(self, lines):
        with self.lock:
            try:
                voice, aligner, spoken = self.engine(self.data), Aligner(self.data), []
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
    options.add_argument("--data", type=Path, default=HERE / "data", help="folder for the models and the recorded voices")
    options.add_argument("--port", type=int, default=8083)
    options.add_argument("--prepare", action="store_true", help="download the models and stop")
    args = options.parse_args()
    args.data.mkdir(parents=True, exist_ok=True)
    engine = {"voxcpm": VoxCpm, "kokoro": Kokoro}[args.engine]
    if args.prepare:
        engine.prepare(args.data)
        Aligner(args.data)
        return
    print(f"Voice server ({args.engine}) on http://localhost:{args.port}")
    ThreadingHTTPServer(("127.0.0.1", args.port), handler(Studio(engine, args.data))).serve_forever()


if __name__ == "__main__":
    main()
