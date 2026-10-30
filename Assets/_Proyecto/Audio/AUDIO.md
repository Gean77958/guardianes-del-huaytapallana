# Audio – Guardianes del Huaytapallana

Todo el audio se generó por código para este proyecto (síntesis propia, **sin licencias de terceros**).
Los generadores están en `Herramientas/audio/` (Python 3 + numpy + scipy): se pueden ajustar y volver a exportar.

## Cómo funciona en el juego

- **`GestorAudio`** (`Scripts/Audio/GestorAudio.cs`) se crea solo al iniciar el juego y vive entre escenas:
  no hay que ponerlo en ninguna escena ni ejecutar ningún menú.
- Carga los clips de `Audio/Resources/Audio/` y elige la música y el ambiente por el nombre de la escena:

| Escena | Música | Ambiente | Pasos |
|---|---|---|---|
| `Menu_Inicio` | `musica_menu` | — | — |
| `Zona1_Puna` (y sandbox) | `musica_zona1_puna` | `amb_puna` (aves, ichu, brisa) | pasto |
| `Zona2_Laderas` | `musica_zona2_laderas` (huayno) | `amb_laderas` (arroyo de deshielo) | grava |
| `Zona3_Glaciar` | `musica_zona3_glaciar` | `amb_glaciar` (viento, hielo que cruje, goteo) | nieve |
| Pantalla final | `musica_final_bueno` (índice ≥ 40) / `musica_final_triste` | — | — |

- Cambio de zona: la música se funde con la pantalla negra y la nueva entra con fundido cruzado.
- En **pausa** la música baja y se filtra (suena "detrás de la puerta").
- Efectos que suenan solos, **sin tocar los scripts de mecánicas** (escucha eventos y estados):
  recoger / cambiar de residuo / depositar bien o mal (`RecolectorResiduos`), hito descubierto
  (`RecorridoHUD.Vistos`), paso por el portal (`ContinuidadPartida.ZonasCompletas`), botones (hover y clic),
  cóndor lejano cada 35–70 s.
- Efectos con una línea en el script: desprendimiento de hielo (`Desprendimiento`), caída en grieta (`Grieta`),
  voz de los guías letra por letra, abrir/avanzar/cerrar diálogo (`DialogoGuia`).
- `AudioGuardian` usa los pasos de la zona, salto, aterrizaje y respiración del pack
  (si faltan, sigue usando los efectos provisionales generados por código).

## Volúmenes (Ajustes)

Menú principal y pausa → **AJUSTES**: volumen general, música, ambiente y efectos, pantalla completa y calidad.
Se guardan en `PlayerPrefs` (`vol_general`, `vol_musica`, `vol_ambiente`, `vol_efectos`, `calidad`).

## Archivos

| Carpeta | Contenido | Importación (automática, `Editor/ImportarAudio.cs`) |
|---|---|---|
| `Resources/Audio/Musica` | 6 pistas (bucles de 48–64 s + 2 finales) | Streaming, Vorbis 60 % |
| `Resources/Audio/Ambiente` | 3 bucles de 40 s | Streaming, Vorbis 60 % |
| `Resources/Audio/Efectos` | 35 efectos cortos | Descomprimir al cargar, ADPCM, mono |

Instrumentos sintetizados: **quena** (tono con soplo y vibrato), **charango** (cuerdas dobles Karplus-Strong),
**bombo legüero**, **chajchas**, colchón de cuerdas y campanas de cristal (glaciar). Las pistas de bucle
están cortadas para unirse sin salto (la cola de reverberación se envuelve al inicio).

## Reemplazar un sonido

Basta con poner otro archivo **con el mismo nombre** en la misma carpeta (`.ogg` o `.wav`).
Para regenerar todo: `python3 Herramientas/audio/music.py salida` y `python3 Herramientas/audio/sfx.py salida`,
luego convertir música y ambientes a OGG.
