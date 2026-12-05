# Guardianes del Huaytapallana

Videojuego 3D en Unity sobre el retroceso glaciar del nevado Huaytapallana (Huancayo, Junín, Perú).

**ODS principal:** 13 – Acción por el clima
**ODS secundarios:** 6 – Agua limpia y saneamiento · 15 – Vida de ecosistemas terrestres

**Universidad Continental – Huancayo**

---

## Equipo

| Integrante | Rol principal |
|---|---|
| Gean Carlos Mandujano Coronel | Programación y sistemas (índice de salud, misiones, diálogos, efectos) |
| Jhovani Jumpa Fierro| Level design, ambientación, diálogos con datos verificados, GDD |

## Enlaces del proyecto

- **GDD (Figma):** https://www.figma.com/board/lKB2WIJBXjNRSHtjMzERI4/GDD---Guardianes-del-Huaytapallana
- **Tablero Trello:** https://trello.com/b/0HnpdzAJ/guardianes-del-huaytapallana-desarrollo-del-videojuego-3d
- **JUEGO FINAL:**https://play.unity.com/api/v1/games/game/26a7fa1f-6fd0-41a2-aaee-8ec1befe4b2b/build/latest/frame
- **TRAILER**:**https://drive.google.com/file/d/18wEdmvVa34qsGqmCDBrMpaP6DqKSue2M/view 

## Estado del juego

Flujo jugable: **Menu_Inicio → Zona1_Puna → Zona2_Laderas → Zona3_Glaciar → pantalla final**.

| Parte | Estado | Cómo armarla |
|---|---|---|
| Menú de inicio | Listo: Jugar / Cómo jugar / Salir | Guardianes → ★ Armar menú de inicio |
| Zona 1 – Puna | Lista: ambientación, fauna, 7 hitos, guía Don Mateo, residuos, salida | Guardianes → ★ Armar Zona 1 completa (luego Mecánicas y Personaje de Gean) |
| Zona 2 – Laderas | Lista: valle glaciar, laguna, aluvión, falla, líneas del hielo, 7 hitos, guía Rosa | Guardianes → ★ Armar Zona 2 completa |
| Zona 3 – Glaciar | Lista: hielo, grietas, desprendimientos, nieve, 7 hitos, guía Ana, mirador y final | Guardianes → ★ Armar Zona 3 completa |

Diálogos: cada zona tiene un guía que habla al acercarse (Enter / clic avanza, **T** vuelve a hablar).
Residuos y contenedores en las 3 zonas; el índice de salud y los KPIs pasan de una zona a otra (`ContinuidadPartida`).
Esc = pausa. Brújula al próximo lugar. Para probar rápido en Play: **Guardianes → Pruebas (en Play)**. Ver `Assets/_Proyecto/Ambientacion/Laderas/LADERAS_ZONA2.md` y el GDD de Figma.

### Pulido profesional (audio, animación e interfaz)

Todo funciona solo al dar Play: **no hay que ejecutar menús ni tocar las escenas**.

- **Música original por zona** (quena, charango, bombo; síntesis propia sin licencias de terceros): menú, Puna, Laderas (huayno), Glaciar y dos finales según el índice de salud. Cambia con fundido cruzado y baja en la pausa.
- **Ambientes en bucle**: aves e ichu (Puna), arroyo de deshielo (Laderas), viento, hielo que cruje y goteo (Glaciar).
- **Efectos**: pasos según el suelo (pasto, grava, nieve), salto, recoger, depositar bien/mal, hito descubierto, portal, desprendimiento de hielo, grieta, cóndor, botones y "voz" de los guías letra por letra.
- **Guías animados**: respiran, parpadean, siguen al Guardián con la cabeza, mueven la boca y los brazos al hablar; modelo con nariz, orejas, cejas, cabello, manos y zapatos.
- **Interfaz**: tipografía Inter (SIL OFL), paneles que entran animados, botones con sonido y hover, y nueva ventana **AJUSTES** (menú y pausa) con volumen general, música, ambiente, efectos, pantalla completa y calidad.

- **Pantalla de carga** entre zonas con un dato verificado del apu, **menú** con paisaje pintado, acercamiento lento y nieve, y **estrellas (1 a 3)** en la pantalla final.

- **Minimapa (M)**, **bitácora de datos por zona (J)**, puntos flotantes del índice, **dificultad Normal / Experto** (Ajustes) y **récord** en el menú.

- **Soporte de mando** (Xbox / PlayStation): stick izq. moverse, stick der. mirar, L3/LT correr, A saltar y avanzar diálogos, Y recoger/depositar, X hablar, cruceta ←/→ cambiar residuo, ↑ minimapa, ↓ KPIs, LB/RB zoom, Start pausa, Select bitácora. Los menús se navegan con cruceta y A. La ayuda de controles cambia sola al conectar un mando.

- **Paneles interpretativos** (Guardianes → Arte → ★ Paneles interpretativos grandes): 6 paneles de 4,4 × 2,6 m con techito de madera, franja del color de la zona, título grande, explicación y fuente, en tipografía Inter y legibles de lejos. Uno de bienvenida al inicio de cada zona (qué es el lugar y qué hay que hacer) y los de los datos: dónde llegaba el hielo en 1976 y 2006 (INGEMMET), el frente del glaciar hoy (INAIGEM) y el área cerrada desde 2025 (Ordenanza Regional 418-2025-GRJ/CR).

- **Zona 1 con el arte de Gean**: terreno estilizado de su prueba (paja, puna verde, tierra ocre, sendero), macizo glaciar low-poly del Huaytapallana, cordillera mejorada, su sol, cielo y post-procesado (Guardianes → Arte → ★ Llevar arte de Carlos a Zona 1).

- **Zona 2 – Laderas, diseño 3D propio** (★ Diseño 3D propio – Zona 2 Laderas): laguna glaciar turquesa con oleaje animado y espuma en la orilla real del terreno; arroyos de deshielo que bajan del frente del glaciar a la laguna y el desagüe por el cauce del aluvión (el agua corre); bloques erráticos que dejó el hielo; gaviotas andinas volando sobre la laguna; pajonal y grava pintados; roca con vetas y liquen; cielo de la tarde.

- **Zona 3 – Glaciar, diseño 3D propio** (★ Diseño 3D propio – Zona 3 Glaciar): seracs de hielo cristalino facetado; nieve soplada por el viento en las crestas; banderines que flamean; nieve con ondulaciones de viento y hielo azul con grietas; cielo frío de altura.

- **Mirador del tiempo** (Zona 3, antes de la pantalla final): la cámara se eleva hacia el nevado y un velo de hielo cubre hasta donde llegaba el glaciar en 1976; se retira año a año hasta 2006 mientras el contador baja de 40,2 km² a 17,1 km² (−57 %, INGEMMET boletín CPG15-086). Prueba: Guardianes → Pruebas (en Play) → Ver Mirador del tiempo.

- **Guía de especies**: la primera vez que te acercas a una vicuña, vizcacha, cóndor, queñual o ichu aparece la tarjeta "Nueva especie registrada" con un dato verificado y su fuente; contador ESPECIES n/5 durante toda la partida.

- **Ambiente vivo en las 3 zonas** (automático al dar Play, `AmbienteZona`): post-procesado URP por zona (tono fílmico ACES, bloom en la nieve, color, sombras y viñeta; Puna cálida, Laderas neutra, Glaciar fría) con antialiasing SMAA, **sombras de nubes** que recorren el terreno, **viento** que mece el ichu y los queñuales con ráfagas, y motas de polvo flotando al sol.

- **Área jugable compacta** (`LimiteRecorrido`): el Guardián se mueve en un corredor de 40 m a cada lado del recorrido (inicio → lugares → salida), con ramales hacia residuos o contenedores alejados. Más allá es paisaje de fondo y aparece el aviso "zona protegida". El borde se marca con **apachetas** (montículos de piedra de los caminos andinos).

- **Fauna en Laderas y Glaciar**: vicuñas en la parte baja de la Zona 2, **vizcachas** (*Lagidium peruanum*) sobre las rocas del canchal y la morrena (se paran alertas y **silban** al acercarte, y saltan a esconderse entre las piedras) y cóndores planeando en las zonas 2 y 3. Menú: Guardianes → Ambientación → ★ Fauna de Laderas y Glaciar.

- **Flora andina integrada** (arte de Gean en las zonas reales): queñuales (*Polylepis*) con el modelo nuevo en la Puna y bosquecillos en las laderas bajas de la Zona 2; matas de ichu (*Jarava ichu*) detalladas junto al sendero en ambas zonas. Menú: Guardianes → Ambientación → ★ Flora andina de Carlos en la escena actual.

- **Reto ODS** al final de cada zona: preguntas sobre los datos verificados del recorrido, vinculadas a las metas 6.6, 12.5, 13.1, 13.3 y 15.4 de la Agenda 2030, con explicación y fuente.

- **Continuar partida**: al empezar la Zona 2 o la Zona 3 el juego guarda cómo llegaste (índice de salud, residuos, tiempo, Reto ODS, especies y bitácora). En el menú aparece CONTINUAR con la zona y el índice, y te deja en el inicio de esa zona. NUEVA PARTIDA borra lo guardado, y al terminar el juego también se borra (`PartidaGuardada`).

- **Objetivos de la zona** (`ObjetivosZona`): lista a la izquierda, debajo de la brújula, con lo que falta en cada zona: hablar con el guía, descubrir los lugares, limpiar el camino (opcional, sube el índice), responder el Reto ODS y llegar al portal o al mirador. Marca en verde lo que ya hiciste y debajo del objetivo actual da una pista con la tecla o el botón del mando que toca usar. La tecla O la oculta o la muestra.

- **Logros**: 8 logros que se consiguen jugando (terminar la Puna, llegar al glaciar, registrar todas las especies, clasificar 10 residuos sin error, cruzar una zona sin agotarse, acertar todo el Reto ODS, terminar con índice 80 o más y terminar en Experto). Al conseguir uno sale un aviso a la izquierda; quedan guardados entre partidas y se ven en el botón LOGROS del menú y en la pantalla final (`Logros`).

Detalle técnico: `Assets/_Proyecto/Audio/AUDIO.md`. Generadores de audio: `Herramientas/audio/`.

## Requisitos técnicos

- **Unity:** `6000.3.23f1` (Unity 6.3 LTS) — ambos integrantes DEBEN usar esta misma versión
- **Plantilla:** Universal 3D (URP)
- **Control de versiones:** Git + GitHub Desktop + Git LFS

## Estructura de carpetas

```
Assets/
├── _Proyecto/            ← TODO lo nuestro va aquí
│   ├── Escenas/
│   │   ├── Zona1_Puna.unity
│   │   ├── Zona2_Laderas.unity
│   │   ├── Zona3_Glaciar.unity
│   │   ├── Menu_Inicio.unity
│   │   └── Pruebas/      ← escenas personales para experimentar
│   ├── Scripts/
│   ├── Prefabs/
│   ├── Materiales/
│   ├── Modelos/
│   ├── Animaciones/
│   ├── Audio/
│   ├── UI/
│   └── Datos/            ← ScriptableObjects (diálogos, misiones)
└── (assets descargados: StarterAssets, packs de naturaleza, skybox…)
```

## Dueños de escenas

Solo el dueño edita su escena. Si necesitas algo en la escena del otro, avisa primero.

| Escena | Dueño |
|---|---|
| Menu_Inicio | gean |
| Zona1_Puna | [gean |
| Zona2_Laderas | jhovani |
| Zona3_Glaciar | [jhovanni |

## Reglas de trabajo

1. Antes de abrir Unity: **Fetch/Pull** en GitHub Desktop.
2. Nunca editar la misma escena al mismo tiempo.
3. Commits pequeños y con mensaje claro: `Zona1: agrega sistema de clasificación de residuos`.
4. Hacer commit **antes** de usar Claude Code u otra IA sobre el proyecto.
5. Push al menos una vez al día.
6. Fusionar la rama personal con `main` cada 1–2 días.
7. Importar solo los assets que se usan (no packs enteros innecesarios).

## Fuentes principales

- INAIGEM (2023). *Inventario Nacional de Glaciares y Lagunas de Origen Glaciar 2023.* SINIA – MINAM.
- Barzola Fretel (2024). *Dinámica glaciar del nevado Huaytapallana y su relación con la variabilidad climática 1993–2023.* Tesis, Universidad Continental.
- *Cambio climático y retroceso glaciar en la Cordillera Huaytapallana, Perú.* Tecnología y Ciencias del Agua (2020).
- Gobierno Regional de Junín. Ordenanza Regional N° 418-2025-GRJ/CR (cierre del ACR Huaytapallana).
