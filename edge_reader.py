import asyncio
import os
import subprocess
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "voice_lib"))
import edge_tts


async def stream_part(voice, part):
    ffmpeg = os.environ.get("QINGDU_FFMPEG") or "ffmpeg.exe"
    proc = subprocess.Popen([ffmpeg, "-loglevel", "error", "-probesize", "4096",
                             "-analyzeduration", "0", "-f", "mp3", "-i", "pipe:0",
                             "-f", "s16le", "-ar", "24000", "-ac", "1", "pipe:1"],
                            stdin=subprocess.PIPE, creationflags=subprocess.CREATE_NO_WINDOW)
    try:
        async for item in edge_tts.Communicate(part, voice, connect_timeout=15, receive_timeout=60).stream():
            if item["type"] == "audio":
                proc.stdin.write(item["data"])
                proc.stdin.flush()
    finally:
        proc.stdin.close()
        if proc.wait() != 0:
            raise RuntimeError("decode")


if __name__ == "__main__":
    asyncio.run(stream_part(sys.argv[1], sys.stdin.buffer.read().decode("utf8")))
