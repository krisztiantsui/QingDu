import asyncio,sys,edge_tts
async def main():
    text=sys.stdin.buffer.read().decode('utf8')
    async for part in edge_tts.Communicate(text,sys.argv[1],connect_timeout=15,receive_timeout=40).stream():
        if part["type"]=="audio":
            sys.stdout.buffer.write(part["data"])
asyncio.run(main())
