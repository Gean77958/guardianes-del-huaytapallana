# Zona 1 – Puna: recorrido jugable

Herramienta: menú **Guardianes → Recorrido → ★ Armar recorrido jugable (escena actual)**.
Requiere haber ejecutado antes **★ Armar Puna**. Se puede volver a ejecutar: borra `=== RECORRIDO (generado) ===` y lo arma igual.

## Qué agrega

| Elemento | Detalle |
|---|---|
| Guardián | Personaje en tercera persona (poncho, chullo, mochila) armado con primitivas. Script `Scripts/Jugador/GuardianJugador.cs` |
| Cámara | `Scripts/Jugador/CamaraTerceraPersona.cs` — mouse mira, rueda acerca, Esc suelta el cursor, clic lo toma. La `CamaraLibre` queda desactivada |
| Aliento | Correr gasta aliento rápido por la altura; si se agota, el Guardián va más lento y sale el aviso "¡Te falta el aire!" |
| 7 hitos | Postes con una gema de color que flota. Al acercarse aparece una tarjeta corta: cifra grande + 1 línea + fuente. El hito se apaga en gris |
| HUD | Zona y altitud, contador "LUGARES x/7", barra de aliento, tarjeta de dato y aviso final. Se arma por código (`Scripts/Recorrido/RecorridoHUD.cs`) |
| Borde de la laguna | 48 colisionadores invisibles en la orilla, calculada leyendo la altura del terreno |
| Límites | El Guardián no puede salir del terreno de 1 km² |

## Controles

WASD / flechas moverse · Shift correr · Espacio saltar · Mouse mirar · Rueda acercar · Esc soltar cursor

## Datos de los hitos y fuentes

| # | Hito | Cifra | Dato | Fuente |
|---|---|---|---|---|
| 1 | El apu de los huancas | APU | Apu protector del pueblo huanca; huayta = flor, pallana = recolectora | RPP (25/05/2013) "Junín: Huaytapallana, el apu huanca" |
| 2 | Apacheta | OFRENDA | Montículo de piedras que dejan los caminantes andinos como ofrenda | Tradición andina (dato cultural general) |
| 3 | Laguna de origen glaciar | AGUA | Lagunas Lasuntay y Chuspicocha; de ellas nace el río Shullcas, que abastece a Huancayo | RPP (2013) |
| 4 | Bofedal | ESPONJA | Humedal de altura que funciona como esponja: guarda agua (también del deshielo) y la suelta en meses secos | *Actualidad Ambiental* – SPDA (08/07/2020), "Fuentes de agua amenazadas: bofedales son depredados ante vacíos legales" |
| 5 | Queñual, sembrador de agua | 0,07 % | Retiene y filtra el agua de lluvia; por tala y sobrepastoreo cubre solo el 0,07 % del Perú | SERFOR, en *Actualidad Ambiental* – SPDA (09/07/2025), "Conoce a la queñua: el árbol sembrador de agua" |
| 6 | Más calor en el valle | +1,8 °C | Temperatura mínima anual en Huancayo: 3,4 °C → 5,2 °C (1986–2016) | *Tecnología y Ciencias del Agua* 11(2), 2020, pp. 229– |
| 7 | Mirador del Huaytapallana | −59 % | Glaciar: 35,6 km² (1976) → 14,5 km² (2006). Cierre del área en 2025 por riesgo de avalanchas sobre la laguna Lasuntay | Zubieta y Lagos (2010), citado en *Tecnología y Ciencias del Agua* (2020); Gestión (17/06/2025) |

Los textos están en `Scripts/Editor/ArmarRecorridoPuna.cs` (arreglo `DATOS`). Para cambiar un dato: edítalo ahí y vuelve a ejecutar el menú.

## Pendiente / ideas

- Reemplazar el Guardián de primitivas por un modelo con animación cuando lo tengamos.
- Conectar el aviso final con la transición a la Zona 2 (sistema de Carlos).
