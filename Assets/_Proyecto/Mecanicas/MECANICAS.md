# Mecánicas – Residuos e índice de salud

Menú: **Guardianes ▸ Mecánicas ▸ ★ Armar residuos e índice de salud**
Editor: `Assets/_Proyecto/Scripts/Editor/ArmarMecanicas.cs` · Runtime: `Assets/_Proyecto/Scripts/Mecanicas/`
Namespace: `Guardianes.Mecanicas` · Escena prevista: `Escenas/Pruebas/Carlos_Sandbox.unity`

## Idea

Causa → consecuencia. El Guardián recoge residuos de la puna y los clasifica en los
contenedores. Clasificar bien sube el **índice de salud del Huaytapallana**; clasificar mal o
dejar basura junto a la laguna lo baja. El índice se ve en el HUD y en el paisaje: el agua de la
laguna pasa de turbia a clara y el bofedal de pardo a verde.

## Cómo armarlo

1. En la escena: **★ Armar Puna**, **★ Armar recorrido jugable** (y si se quiere **★ Aplicar iluminación**).
2. **★ Armar residuos e índice de salud**. Guarda la escena y los assets al terminar.

Es repetible: borra y rearma `=== MECANICAS (generado) ===`. **No poner nada a mano dentro.**
No modifica nada de los otros menús: busca la Puna, la `Laguna`, el sendero (desde `IchuPuna`),
los hitos (`PuntoInfo`), `Inicio_Jugador` y el Guardián (`GuardianJugador`) por nombre o tipo.
Si se vuelve a ejecutar **★ Armar Puna** o **★ Armar recorrido jugable**, hay que volver a
ejecutar este menú después.

## Qué crea

| Elemento | Dónde | Notas |
|---|---|---|
| `Sistema_IndiceSalud`, `Sistema_KPIs`, `Sistema_Recolector`, `HUD_Mecanicas`, `Efecto_Bofedal` | escena, dentro de la raíz | Un componente cada uno. |
| `Contenedores` (4) | junto al inicio del sendero, a la izquierda | Plástico, vidrio, metal y orgánico, con etiqueta. Tienen colisión. |
| `Residuos` (15) | 6 junto al sendero, 4 junto a hitos, 5 en la orilla de la laguna | Semilla fija `900058`, apoyados en el terreno. |
| `Bofedal_Champas` | anillo alrededor de la laguna | Champas (cojines) del bofedal: una sola malla. |
| 6 `TipoResiduo` | `Assets/_Proyecto/Datos/Residuos/` | Datos editables. |
| Prefabs, materiales y malla | `Assets/_Proyecto/Mecanicas/{Prefabs,Materiales,Mallas}/` | Se reutilizan: mismo GUID al re-ejecutar. |

El bofedal de la Puna es una capa de textura del terreno, no un objeto. Teñirla en Play
modificaría `Terreno_Puna.asset`, por eso el menú agrega las champas como objeto propio.

Al re-ejecutar, los `TipoResiduo` se actualizan (nombre, categoría, prefab) pero **el
"dato educativo" ya escrito nunca se borra**.

## Controles

| Tecla | Acción (InputSystem_Actions, mapa Player) |
|---|---|
| **E** | `Interact`: recoger el residuo cercano / depositar en el contenedor cercano |
| **1 / 2** | `Previous` / `Next`: elegir cuál de los residuos que llevas se deposita |
| **Tab** | Mostrar / ocultar los KPIs |

`Interact` tiene la interacción *Hold* en el asset; el código usa `WasPressedThisFrame()`, que
responde al presionar sin esperar. Se leen las acciones de todo el proyecto
(`InputSystem.actions`), que ya apuntan a `InputSystem_Actions`. No se tocó ProjectSettings.

## Reglas

| Evento | Índice | Mensaje |
|---|---|---|
| Inicio | **40** / 100 | — |
| Depósito correcto | **+3** | Título verde y el *dato educativo* del residuo. |
| Depósito incorrecto | **−2** | En qué contenedor iba (y su color) y por qué. |
| Residuo tirado junto a la laguna | **−0,5 cada 30 s** | Una sola penalización activa por residuo; se detiene al recogerlo. |
| Capacidad | máx. **3** residuos | Con 3, la indicación pide ir a los contenedores. |

Todos los valores están en el Inspector (`RecolectorResiduos`, `Residuo`, `IndiceSalud`).

## Scripts (`Assets/_Proyecto/Scripts/Mecanicas/`)

| Script | Qué hace |
|---|---|
| `IndiceSalud` | Singleton 0–100 (inicia en 40). `Sumar(cantidad, motivo)`, `Restar(cantidad, motivo)`, `Valor`, `Normalizado` (0–1), `UltimoMotivo`. Eventos `OnIndiceCambio(float valor)` y `OnMotivo(float cambio, string motivo)`. |
| `TipoResiduo` | ScriptableObject: `nombre`, `categoria`, `prefab`, `datoEducativo`. Incluye `CategoriaResiduo` y `Categorias` (nombres, colores de contenedor y "por qué"). |
| `Residuo` | Residuo en el mapa. Lista estática `Residuo.Activos`. Si `cercaLaguna`, penaliza cada `intervalo` s. |
| `Contenedor` | Contenedor de una `categoria`. Lista estática `Contenedor.Todos`. |
| `RecolectorResiduos` | Lee las acciones, recoge (capacidad 3) y deposita; suma/resta al índice y avisa al HUD (`OnCargaCambio`, `OnDeposito`). Encuentra al Guardián en runtime: no se agrega nada al Guardián generado. |
| `EfectoBofedal` | Según el índice, interpola el color y el brillo del agua de `Laguna` (turbia/verdosa → clara) y el color de `Bofedal_Champas` (pardo → verde). Usa `MaterialPropertyBlock`: los materiales de Jhovani no cambian. |
| `KPIsPartida` | Residuos recogidos, depositados bien/mal, % de acierto, errores por categoría, tiempo, índice inicial y final. Al salir de Play guarda un JSON en `Application.persistentDataPath/KPIs/` (la ruta sale en la consola). |
| `HUDMecanicas` | HUD propio (no toca `RecorridoHUD`): barra "Salud del Huaytapallana" con color rojo → verde y último motivo (arriba al centro), carga (abajo a la derecha), indicación de la E, mensaje de depósito y panel de KPIs (Tab). |

## Cómo lo usarán las zonas 2 y 3

El índice es uno solo para toda la partida. Desde cualquier script:

```csharp
using Guardianes.Mecanicas;

IndiceSalud.Instancia?.Sumar(5f, "Plantaste un queñual");
IndiceSalud.Instancia?.Restar(3f, "Fogata en el pajonal");

// reaccionar a cambios (efectos, música, diálogos)
void OnEnable()  { if (IndiceSalud.Instancia != null) IndiceSalud.Instancia.OnIndiceCambio += AlCambiar; }
void OnDisable() { if (IndiceSalud.Instancia != null) IndiceSalud.Instancia.OnIndiceCambio -= AlCambiar; }
void AlCambiar(float valor) { /* 0–100 */ }
```

- **Nuevos residuos:** crear un `TipoResiduo` (menú *Create ▸ Guardianes ▸ Tipo de residuo*) con
  su prefab (raíz con el componente `Residuo`) y colocarlo; el recolector y los contenedores ya
  lo aceptan.
- **Nuevos efectos visibles:** copiar el patrón de `EfectoBofedal` (buscar por nombre en
  `Start`, teñir con `MaterialPropertyBlock` según `IndiceSalud.Instancia.Normalizado`).
- **KPIs propios de cada zona:** agregar contadores a `KPIsPartida` y al `Registro` del JSON.
- Si la zona está en otra escena, poner un `Sistema_IndiceSalud`. Para conservar el valor entre
  escenas habría que agregarle `DontDestroyOnLoad`; hoy no lo tiene porque todo ocurre en una escena.

## Pendientes

- ~~**Datos educativos**~~ ✔ Completados con dato y fuente (Jhovani, ver GDD § Datos verificados).
- ~~**Colores de contenedores**~~ ✔ Verificados: coinciden con la tabla de **ámbito no municipal** de la
  NTP 900.058:2019 (azul papel, blanco plástico, amarillo metales, marrón orgánicos, plomo vidrio, rojo
  peligrosos, negro no aprovechables). En el **ámbito municipal** todo lo aprovechable va al verde.
  Fuente: Andina (28/04/2019), "Inacal invoca a ciudadanía aplicar norma peruana para almacenar residuos sólidos".
- Los residuos son algo más grandes que en la realidad (×1,5) para que se vean en la puna.
