# Zona 1 – Puna: ambientación

Herramienta: menú **Guardianes → Ambientación → ★ Armar Puna (escena actual)**.
Arma todo en la escena abierta (pensada para `Jhovani_Sandbox` y luego `Zona1_Puna`). Se puede volver a ejecutar: borra `=== PUNA (generado) ===` y lo arma de nuevo igual (semilla fija).

| Elemento | Qué representa |
|---|---|
| Terreno 1 km² ondulado, sube hacia el norte | Puna a ~4 400 m s. n. m. al pie del Huaytapallana |
| Ichu (matas doradas) | *Jarava ichu*, pasto típico de la puna |
| Laguna + bofedal verde | Laguna de origen glaciar y humedal altoandino |
| Rocas con líquenes | Morrenas y afloramientos |
| Queñuales | Bosques de *Polylepis*, árbol nativo de altura |
| Apachetas | Montículos de piedra que dejan los caminantes andinos |
| Sendero de tierra | Guía al jugador desde `Inicio_Jugador` hacia el nevado |
| Cordillera con glaciar | Nevado Huaytapallana; la nieve solo cubre la parte alta (retroceso glaciar) |
| Cielo, niebla y viento | Atmósfera delgada de altura, viento generado por código |

Scripts: `Scripts/Ambiente/IchuPuna.cs` (genera el ichu al cargar, no se guarda en el repo), `VientoPuna.cs`, `CamaraLibre.cs` (recorrer en Play: WASD, Q/E, clic derecho para mirar, Shift rápido).
Assets generados: `Assets/_Proyecto/Ambientacion/Puna/`.
