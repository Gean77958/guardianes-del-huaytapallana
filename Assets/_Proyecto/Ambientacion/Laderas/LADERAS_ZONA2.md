# Zona 2 – Laderas: ambientación y recorrido

Herramienta rápida: menú **Guardianes → ★ Armar Zona 2 completa (abre Zona2_Laderas)**.
Por partes: **Guardianes → Ambientación → ★ Armar Laderas – Zona 2** y luego **Guardianes → Recorrido → ★ Armar recorrido Laderas – Zona 2**.
Se pueden volver a ejecutar: borran `=== LADERAS (generado) ===` y `=== RECORRIDO LADERAS (generado) ===` y los arman igual (semilla fija). Los assets se reutilizan con el mismo GUID.

## Idea del nivel

La Zona 1 enseña **qué** es el Huaytapallana; la Zona 2 enseña **qué deja el glaciar al irse**. El jugador sube por el terreno que antes estaba bajo el hielo y ve las huellas del retroceso: morrenas, una laguna nueva represada por piedras sueltas, el cauce de un aluvión y dos líneas que marcan dónde estaba el frente del glaciar.

## Diseño del nivel (de abajo hacia arriba)

| Tramo | Qué ve el jugador | Para qué sirve |
|---|---|---|
| Inicio (z = −450) | Pajonal seco con ichu, el valle en U se abre hacia el glaciar | Orientación: el glaciar y el macizo al fondo guían la vista |
| Línea de 1976 | Fila de piedras pintadas de azul oscuro que cruza el valle + cartel | Hito 1: aquí llegaba el hielo |
| Escalón en el suelo | Escarpa de ~3,5 m que cruza el valle | Hito 2: falla del Huaytapallana |
| Cauce seco al oeste | Zanja con bloques grandes arrastrados | Hito 3: aluvión de 1990 |
| Lomas laterales | Morrenas a ambos lados del valle, con más rocas | Hito 4: qué es una morrena |
| Laguna turquesa | Laguna con témpanos, cerrada por un dique de morrena | Hito 5: por qué estas lagunas son de riesgo |
| Línea de 2006 | Fila de piedras celestes + cartel, 548 m más arriba que la de 1976 | Hito 6: la nieve se va más arriba |
| Frente del glaciar | Seracs (bloques de hielo) y el portal de salida | Hito 7 + salida a la Zona 3 |

- **Escala real del retroceso:** las dos líneas del hielo están separadas **548 m** medidos sobre el sendero, que es lo que retrocedió el frente sobre la laguna Lasuntay entre 1976 y 2006. El jugador lo "camina".
- **Aliento:** correr gasta un poco más que en la Puna (estamos más alto).
- **Salida:** el portal al final del sendero solo deja pasar cuando se descubrieron los 7 hitos; si faltan, avisa cuántos. Carga `Zona3_Glaciar`.
- **Límites:** borde de la laguna con colisionadores invisibles y límite del terreno de 1 km².

## Datos de los hitos y fuentes

| # | Hito | Cifra | Dato | Fuente |
|---|---|---|---|---|
| 1 | Aquí llegaba el hielo en 1976 | 548 m | Entre 1976 y 2006 el frente del glaciar sobre la laguna Lasuntay retrocedió 548 m | INGEMMET, boletín CPG15-086 |
| 2 | Falla del Huaytapallana | 1969 | Falla geológica activa; el 1/10/1969 un sismo asociado a ella causó daños | INGEMMET, boletín CPG15-086 |
| 3 | Aluvión de 1990 | +3 000 | 28/12/1990: aluvión en la subcuenca del Shullcas, más de 3 000 damnificados en Huancayo y anexos | INGEMMET, boletín CPG15-086 |
| 4 | Morrena | MORRENA | Loma de piedras y arena que empujó el glaciar; marca hasta dónde llegó | Dato geológico general |
| 5 | Dique de morrena | DIQUE | Lasuntay y Chuspicocha están represadas por diques de morrena; se vigilan como lagunas de riesgo | INGEMMET (CPG15-086); SINIA – MINAM |
| 6 | La nieve se va más arriba | +158 m | La línea de equilibrio del glaciar subió unos 158 m entre 1976 y 2006 | INGEMMET, boletín CPG15-086 |
| 7 | Glaciares del Perú | −56 % | El Perú perdió el 56 % de su superficie glaciar en 58 años; el Huaytapallana está entre las cordilleras que perdieron entre 55 % y 80 % | INAIGEM, Inventario Nacional de Glaciares 2023 (Caretas, 17/04/2024) |

Los textos están en `Scripts/Editor/ArmarRecorridoLaderas.cs` (arreglo `DATOS`). Para cambiar un dato: edítalo ahí y vuelve a ejecutar el menú.

**Ojo con las cifras de superficie:** INGEMMET da 40,2 km² (1976) → 17,1 km² (2006), −57,4 %; Zubieta y Lagos (2010), usado en el hito 7 de la Zona 1, da 35,6 → 14,5 km², −59 %. Son mediciones distintas del mismo periodo; en el juego se cita cada una con su fuente.

## Scripts

- `Scripts/Editor/AmbientarLaderas.cs` — terreno, laguna, rocas, cauce, líneas del hielo, carteles, glaciar, macizo, cielo y luz.
- `Scripts/Editor/ArmarRecorridoLaderas.cs` — Guardián, hitos, HUD, borde de la laguna y salida. También el menú **Recorrido → Agregar salida a la siguiente zona** (sirve para poner la salida de la Zona 1 a la 2).
- `Scripts/Recorrido/SalidaZona.cs` — portal que pasa a la siguiente escena al completar los hitos.

## Integración con lo de Carlos

Sus menús funcionan también en `Zona2_Laderas` (preguntan "¿Continuar igual?" porque están pensados para `Carlos_Sandbox`: responder **Sí**):

1. **Personaje → ★ Mejorar modelo del Guardián** y **★ Aplicar animación procedural**
2. **Pulido → ★ Aplicar sonidos del guardián**
3. **Mecánicas → ★ Armar residuos e índice de salud** (si se quiere recolección también en esta zona)

Si se vuelve a ejecutar **★ Armar Zona 2 completa**, hay que repetir estos menús después.

## Pendiente / ideas

- Mantener el índice de salud entre escenas (`DontDestroyOnLoad` en `IndiceSalud`, sistema de Carlos).
- Zona 3 – Glaciar: ver el GDD.

**Diálogo de Rosa sobre el carbono negro (nov. 2026):** el hollín de la quema de pastizales y del parque automotor llega al nevado y acelera el deshielo porque absorbe calor. Fuente: INAIGEM, declaraciones en Panamericana (2024) y Diario Correo sobre el ACR Huaytapallana.
