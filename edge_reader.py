import sys, asyncio, subprocess, os

import edge_tts
async def run(voice,text):
    proc=subprocess.Popen([os.environ.get('QINGDU_FFMPEG','ffmpeg.exe'),'-loglevel','error','-probesize','4096','-analyzeduration','0','-f','mp3','-i','pipe:0','-f','s16le','-ar','24000','-ac','1','pipe:1'],stdin=subprocess.PIPE,creationflags=subprocess.CREATE_NO_WINDOW)
    try:
        async for item in edge_tts.Communicate(text,voice,connect_timeout=15).stream():
            if item['type']=='audio':
                proc.stdin.write(item['data'])
                proc.stdin.flush()
    finally:
        proc.stdin.close()
        if proc.wait()!=0: raise RuntimeError('decode')
if __name__=='__main__':
    asyncio.run(run(sys.argv[1],sys.stdin.buffer.read().decode('utf8')))

