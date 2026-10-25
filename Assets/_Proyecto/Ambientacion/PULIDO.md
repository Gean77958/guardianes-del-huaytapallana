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
- Color `(0.98, 0.99, 1.00)`: blanco casi puro de alta montaña.
- Intensidad `2.1`: sol fuerte sin quemar el suelo (con `3.0` el terreno se veía blanquecino, como un salar;
  `2.1` es ≈ −0.5 EV de luz directa). Se bajó el sol y no el *post exposure* porque este también
  oscurecería el cielo; el azul del skybox procedural no depende de la intensidad del sol.
- Sombras `Soft`, fuerza `0.95`, calidad de sombra suave `Low`: el filtro pequeño da bordes nítidos sin dientes.
- Modo `Realtime` (nada horneado).

### Cielo, ambiente y niebla
- Skybox `Skybox/Procedural`: tinte `(0.32, 0.48, 0.82)`, grosor de atmósfera `0.85`,
  exposición `1.55`, sol `0.03`. Cenit azul cobalto saturado y luminoso (ya no azul marino)
  y horizonte más claro.
- Luz ambiente **Trilight** (tres colores) para controlar el tono de las sombras:
  cielo `(0.48, 0.62, 0.92)` (sombras azuladas), horizonte `(0.62, 0.68, 0.76)`,
  suelo `(0.32, 0.30, 0.26)`. Reflejos desde el skybox, intensidad `1.0`.
- Perspectiva atmosférica con niebla **lineal** de `180 m` a `4 200 m`, color
  `(0.71, 0.79, 0.89)` (= horizonte del cielo). Cantidad aproximada de niebla:

  | Distancia | Niebla |
  |---|---|
  | < 180 m (jugador) | 0 % |
  | 1 km | ≈ 20 % |
  | 1,75 km (nevado) | ≈ 37 % |
  | 4 km (borde del altiplano) | ≈ 95 % |

  La cordillera lejana queda velada y con menos contraste que lo cercano, y el borde del
  altiplano se funde con el horizonte. En URP el skybox no recibe niebla: si el color no
  coincide con el horizonte en pantalla, se ajusta solo `fogColor`.

### Solo tiempo real
- `Iluminacion_TiempoReal.lighting` con *Baked Global Illumination* y *Realtime GI* apagados,
  asignado a la escena. No se genera ni se hornea nada (pensado para laptop con RTX 4050).

### Post-procesado (`Perfil_Puna.asset`)
| Efecto | Valores | Para qué |
|---|---|---|
| Tonemapping | `ACES` | Contraste fílmico y buen manejo del HDR de la nieve. |
| Bloom | umbral `1.3`, intensidad `0.25`, dispersión `0.55`, tinte `(0.92, 0.96, 1.00)` | Brillo suave solo en lo que pasa de blanco (nieve al sol). Umbral ajustado al sol de `2.1`. |
| White Balance | temperatura `−8` | Ligeramente frío. |
| Color Adjustments | contraste `+20`, saturación `+5`, filtro `(0.96, 0.98, 1.00)` | Escena menos lavada, cielo profundo y aire limpio de altura. |
| Color Curves – Hue vs Sat | neutro `0.5`; amarillo-arena (tono `0.11`) → `0.42` (×0.84), `0.16` → `0.45` (×0.90); azul cobalto (`0.62`) → `0.56` (×1.12) | Quita el amarillo de desierto sin dejar el suelo blanquecino, y aviva el cielo. |
| Color Curves – Hue vs Hue | neutro `0.5`; tono `0.11` → `0.535` (+0.035), `0.17` → `0.53` (+0.03) | Gira los amarillos hacia **ocre-oliva** de puna, para que la saturación recuperada no vuelva a ser amarilla. |

Las curvas de color actúan sobre la imagen final, no sobre las texturas: el terreno y los
materiales de Jhovani no cambian. Tonos de referencia (0–1): rojo 0, naranja 0.05–0.08,
amarillo-arena 0.10–0.13, oliva 0.15–0.20, verde 0.33, azul cielo 0.58–0.65.
| Vignette | negro, intensidad `0.18`, suavidad `0.45` | Centra la mirada sin oscurecer los bordes. |

Al re-ejecutar, cada efecto se reutiliza: se desactivan sus overrides y se vuelven a aplicar
solo los de esta tabla.

## No se tocó
- `ProjectSettings/`: no hizo falta.
- `Assets/Settings/` (assets URP compartidos): la **distancia de sombras** del URP en uso
  (`PC_RPAsset`) es de 50 m, así que el nevado y las rocas lejanas no proyectan sombra. Subirla
  afecta a todo el equipo; si se quiere, se decide aparte.
