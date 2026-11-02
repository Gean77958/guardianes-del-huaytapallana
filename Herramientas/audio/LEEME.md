# Generadores de audio

Síntesis propia (sin samples de terceros) de la música, ambientes y efectos del juego.

```
pip install numpy scipy
python3 music.py salida            # 6 pistas de música (WAV)
python3 sfx.py salida              # 3 ambientes + 35 efectos (WAV)
# música y ambientes a OGG para Unity:
ffmpeg -i salida/musica_menu.wav -c:a libvorbis -q:a 5 musica_menu.ogg
```

Destino en Unity: `Assets/_Proyecto/Audio/Resources/Audio/{Musica,Ambiente,Efectos}` (ver `AUDIO.md`).
