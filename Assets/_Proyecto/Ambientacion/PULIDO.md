# Pulido – Iluminación de la Puna

Menú: **Guardianes ▸ Pulido ▸ ★ Aplicar iluminación**
Script: `Assets/_Proyecto/Scripts/Editor/AplicarIluminacion.cs` (namespace `Guardianes.EditorTools`)
Escena prevista: `Assets/_Proyecto/Escenas/Pruebas/Carlos_Sandbox.unity` (en otra escena pide confirmación).

## Cómo usarlo

1. Abrir la escena y armarla con los menús de Ambientación, Fauna y Recorrido.
2. Ejecutar **★ Aplicar iluminación**. Guarda la escena y los assets al terminar.
3. Si se vuelve a ejecutar **★ Armar Puna**, ese menú reescribe el sol, el cielo y la niebla:
   hay que ejecutar **★ Aplicar iluminación** otra vez después.

El menú es repetible: borra y rearma `=== PULIDO (generado) ===` y reutiliza los assets de
`Assets/_Proyecto/Ambientacion/Pulido/` si ya existen (se sobrescriben, mantienen su GUID).
**No poner nada a mano dentro de `=== PULIDO (generado) ===`**: se pierde al re-ejecutar.

## Qué crea o toca

| Elemento | Dónde | Notas |
|---|---|---|
| `=== PULIDO (generado) ===` | escena | Raíz de todo lo generado por este menú. |
| `Volumen_Global` | dentro de la raíz | Volume URP global, prioridad 10, peso 1. |
| `Perfil_Puna.asset` | `Ambientacion/Pulido/` | Perfil del Volume (efectos como sub-assets). |
| `Cielo_Pulido.mat` | `Ambientacion/Pulido/` | Skybox procedural propio (no toca `Cielo_Puna.mat` de la Puna). |
| `Iluminacion_TiempoReal.lighting` | `Ambientacion/Pulido/` | Lighting Settings de la escena sin horneado. |
| Directional Light existente | escena | Se reutiliza la primera que haya; si no hay, crea `Sol` dentro de la raíz. |
| Cámara del Guardián | escena | La que tiene `CamaraTerceraPersona` (o la Main Camera): se activa Post Processing. |

## Ajustes

### Sol (≈4 400 m: aire fino, mucha radiación)
- Rotación `(50°, 18°, 0°)`: sol alto de mediodía andino, ilumina la misma cara del nevado que la Puna.
- Color `(0.94, 0.97, 1.00)`: blanco frío.
- Intensidad `2.2`: sol fuerte (la Puna usaba 1.35).
- Sombras `Soft`, fuerza `0.95`, calidad de sombra suave `Low`: el filtro pequeño da bordes nítidos sin dientes.
- Modo `Realtime` (nada horneado).

### Cielo, ambiente y niebla
- Skybox `Skybox/Procedural`: tinte `(0.22, 0.40, 0.80)`, grosor de atmósfera `0.45`
  (atmósfera fina = azul más profundo), exposición `1.35`, sol `0.03`.
- Luz ambiente y reflejos desde el skybox, intensidad `1.0`.
- Niebla **lineal** de `500 m` a `9 000 m`, color `(0.74, 0.82, 0.92)`: casi nada cerca
  (≈15 % en el nevado, a ~1,75 km) y un velo ligero en el horizonte.

### Solo tiempo real
- `Iluminacion_TiempoReal.lighting` con *Baked Global Illumination* y *Realtime GI* apagados,
  asignado a la escena. No se genera ni se hornea nada (pensado para laptop con RTX 4050).

### Post-procesado (`Perfil_Puna.asset`)
| Efecto | Valores | Para qué |
|---|---|---|
| Tonemapping | `ACES` | Contraste fílmico y buen manejo del HDR de la nieve. |
| Bloom | umbral `1.2`, intensidad `0.25`, dispersión `0.55`, tinte `(0.92, 0.96, 1.00)` | Brillo suave solo en lo que pasa de blanco (nieve al sol). |
| White Balance | temperatura `−12` | Tono general frío. |
| Color Adjustments | contraste `+12`, saturación `+5`, filtro `(0.96, 0.98, 1.00)` | Cielo profundo y aire limpio de altura. |
| Vignette | negro, intensidad `0.18`, suavidad `0.45` | Centra la mirada sin oscurecer los bordes. |

Al re-ejecutar, cada efecto se reutiliza: se desactivan sus overrides y se vuelven a aplicar
solo los de esta tabla.

## No se tocó
- `ProjectSettings/`: no hizo falta.
- `Assets/Settings/` (assets URP compartidos): la **distancia de sombras** del URP en uso
  (`PC_RPAsset`) es de 50 m, así que el nevado y las rocas lejanas no proyectan sombra. Subirla
  afecta a todo el equipo; si se quiere, se decide aparte.
