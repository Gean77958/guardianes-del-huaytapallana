# Dependencias de la prueba artística (`Carlos_ArtTest`)

## Paquete requerido

- **Nombre:** Mountain - Stylized Fantasy Environment (editor: Holotna)
- **Procedencia:** Unity Asset Store
- **Variante:** URP (el paquete trae Built-in, URP y HDRP; solo se usa la URP)
- **Versión de Unity del proyecto:** 6000.3.23f1, URP 17.3
- **Ubicación esperada:** `Assets/Holotna/Mountain/`

El paquete es de terceros y **no se versiona** en este repositorio (`Assets/Holotna/` está en `.gitignore`).
Cada integrante debe importarlo con su propia cuenta de Unity.

## Recursos de `Assets/Holotna/` que usa la prueba

**Prefabs** (`Assets/Holotna/Mountain/Prefabs/`), colocados por `Guardianes → Arte → ★ Crear prueba visual Holotna`:

- Rocas y piedras: `Rock01`, `Rock02`, `Pebbles01`
- Vegetación genérica: `Grass01A`, `Grass01B`, `Grass01C`, `Flower01A`, `Flower01B`, `Flowers01A`, `Flowers01B`, `Bush01`
- Árbol secundario: `Tree01A`, `Tree01B` (genérico; no representa una especie nativa confirmada)

`Rock01`, `Rock02` y `Pebbles01` también los usa `Guardianes → Arte → ★ Mejorar agua y glaciar de la prueba`
(orilla de la laguna y morrena). Sin el paquete, ese menú crea igual el agua, los cauces y el glaciar, pero omite las rocas.

Estos prefabs dependen de los modelos, materiales, texturas y Shader Graph URP del paquete
(`Models/`, `Materials/`, `Textures/`, `Shaders/`).

**Texturas de terreno** (`Assets/Holotna/Mountain/Misc/`), usadas por las capas de
`PruebaArte/Terreno/` (menú `★ Mejorar terreno de la prueba`):

- `Ground02.png` → capa `Roca.terrainlayer`
- `Ground03.png` → capa `Suelo_Humedo.terrainlayer`

No dependen de Holotna: el ichu y el queñual de prueba (`PruebaArte/`), las demás capas del terreno
(`Puna_Paja`, `Puna_Verde`, `Tierra_Ocre`, `Sendero`) ni las escenas `Zona1_Puna`, `Zona2_Laderas`,
`Zona3_Glaciar` y los sandboxes.

## Qué pasa si se abre la prueba sin el paquete

- En `Carlos_ArtTest`, los objetos de `=== PRUEBA ARTÍSTICA HOLOTNA (generado) ===` aparecen como
  **prefabs faltantes** (nombres en rojo en la jerarquía, nada visible en la escena).
- Las capas de terreno **Roca** y **Suelo húmedo** quedan sin textura (zonas lisas o de color incorrecto
  en laderas y en la orilla de la laguna).
- El resto funciona: terreno, sendero, ichu, queñuales, Guardián, hitos y residuos.
- Los menús `Guardianes → Arte` avisan si falta el paquete.

## Cómo importarlo

1. Adquirir el paquete (gratis o de pago según la tienda) con tu cuenta en la Unity Asset Store.
2. En Unity: **Window → Package Manager**, en el desplegable elegir **My Assets**.
3. Buscar **Mountain - Stylized Fantasy Environment**, pulsar **Download** y luego **Import**.
4. En la ventana de importación, importar el contenido de `Assets/Holotna/Mountain/` en su variante **URP**:
   el paquete incluye `_URP/URP.unitypackage`; ábrelo (doble clic en Unity) e impórtalo para obtener
   materiales y shaders URP.
5. **No** importar `Packages/manifest.json` del paquete (añade `com.unity.postprocessing` y una versión
   antigua de Shader Graph) ni aceptar cambios en `ProjectSettings`. Tampoco hace falta la escena demo.
6. Abrir `Assets/_Proyecto/Escenas/Pruebas/Carlos_ArtTest.unity` y comprobar que los prefabs ya no salen
   en rojo. Si hiciera falta, regenerar con `Guardianes → Arte → ★ Regenerar composición completa`
   y `★ Mejorar terreno de la prueba`.

---

# Modelos de terceros versionados (Kenney, CC0)

A diferencia de Holotna, estos modelos **sí están en el repositorio** (`Assets/_Proyecto/Terceros/`) y no hay
que importar nada a mano. Se copiaron solo los modelos que se usan, no los paquetes completos.

| Paquete | Versión | Origen | Licencia | Carpeta |
|---|---|---|---|---|
| Nature Kit | 2.1 (29-04-2020) | https://kenney.nl/assets/nature-kit | CC0 1.0 | `Terceros/Kenney_NatureKit/` |
| Survival Kit | 2.0 (03-04-2024) | https://kenney.nl/assets/survival-kit | CC0 1.0 | `Terceros/Kenney_SurvivalKit/` |

Descargados de kenney.nl el 08-11-2026. Cada carpeta conserva el `License.txt` original del paquete.
CC0: uso libre, incluso comercial, sin obligación de atribución (Kenney agradece el crédito: «Kenney, www.kenney.nl»).

**Modelos usados (16, formato FBX):**

- Nature Kit (`Modelos/`), acopios: `platform_stone`, `stone_largeA`, `stone_smallTopA`, `stone_smallFlatA`,
  `stone_smallFlatB`, `stone_tallA`, `fence_simpleLow`.
- Nature Kit (`Modelos/`), ambientación de la Puna: `rock_tallA`, `rock_tallE`, `rock_largeC`, `rock_largeE`, `stone_tallB`
  (cuerpo → `Laderas/Roca_Pulida`, parte superior → `Laderas/Roca_Liquen_Naranja`; los configura
  `AmbientarPunaPrueba.ConfigurarRocasKenney`, no el menú de los acopios).
- Survival Kit (`Modelos/`): `signpost-single`, `resource-stone-large`, `floor`, `fence`, y su textura
  `Modelos/Textures/colormap.png` (la referencian los cuatro FBX del Survival Kit; se conserva aunque hoy no se vea
  porque el material se reemplaza).

`path_wood` se probó como entablado y se retiró (08-11-2026) porque no se usaba; el entablado usa `floor`.

**Ajustes de importación** (los aplica `Guardianes → Pruebas → Kenney: preparar prefabs de acopios`,
script `Scripts/Editor/PrepararAcopiosKenney.cs`):

- Escala: Nature Kit ×1 (ya viene en metros); Survival Kit ×4 (viene en una rejilla de 0,5 m).
- Sin colliders, sin animación, cámaras ni luces.
- Materiales del FBX reasignados a la paleta `PruebaArte/Acopios/Materiales/Acopio_*` (URP Lit):
  `stone` → `Acopio_Piedra`; `stoneDark`, `_defaultMat` → `Acopio_PiedraOscura`; `wood` → `Acopio_Madera`;
  `colormap` → `Acopio_Madera` (letrero, cerco, tarima) o `Acopio_Piedra` (montón de piedras).

**Prefabs de prueba** (`Assets/_Proyecto/Prefabs/Acopios/`): `Acopio_Apacheta_Kenney` y `Acopio_Laguna_Kenney`.
Son solo el decorado: no incluyen los contenedores ni `EstacionAcopio`. Conservan los nombres `Bandera_Cerrado`,
`Bandera_Abierto`, `Cinta_Cerrado` y `Texto` para enlazarlos luego con `EstacionAcopio`. Las banderas siguen siendo
dos placas finas de Unity, igual que hoy, porque ninguno de los dos kits trae una bandera.

**Integración en `Carlos_ArtTest`** (08-11-2026, menú `Guardianes → Pruebas → Kenney: integrar decorado en Carlos_ArtTest`):
cada `Acopio_Apacheta` y `Acopio_Laguna` de `=== ACOPIOS (prueba) ===` tiene ahora un hijo `Decorado_Kenney`
(instancia del prefab, sin desempaquetar) en lugar de las piezas antiguas (`Plataforma`, `Pirca`, `Poste`, `Letrero`, `Texto`,
banderas y cinta). Los cuatro contenedores no se movieron y `EstacionAcopio.soloCerrado/soloAbierto` apuntan a
`Decorado_Kenney/Bandera_Cerrado`, `Cinta_Cerrado` y `Bandera_Abierto`. El decorado no tiene colliders (como antes).

Ojo: si se vuelve a ejecutar `Guardianes → Pruebas → Armar acopios en Carlos_ArtTest`, se reconstruyen los acopios con el
decorado antiguo; después hay que repetir el menú de integración Kenney.

---

# Ambientación de la Puna (`Carlos_ArtTest`, 08-11-2026)

Script: `Scripts/Editor/AmbientarPunaPrueba*.cs`. Todo lo nuevo vive en la raíz `=== AMBIENTACIÓN PUNA (prueba) ===`
(repetir `AmbientarPunaPrueba.Ambientar()` solo reconstruye esa raíz). Recursos nuevos en `PruebaArte/Puna/`.

**Terreno propio.** `Carlos_ArtTest` usa `PruebaArte/Puna/Terreno_ArtTest_Puna.asset` (copia de
`PruebaArte/Terreno/Terreno_ArtTest.asset`) en su Terrain y su TerrainCollider. **`Zona1_Puna` sigue usando el original**,
que no se modifica. Sobre la copia: dos capas nuevas, el pintado del suelo y el abra del mirador.

- Capas nuevas (sustituyen a las de Holotna solo en la copia): `Puna/Terreno/Roca_Puna.terrainlayer`
  (`Roca_Puna_Pintada.png`) y `Puna/Terreno/Suelo_Humedo_Puna.terrainlayer` (`Suelo_Humedo_Pintado.png`).
  Texturas pintadas propias, repetibles sin costuras, generadas para este proyecto.
- Abra del mirador: rebaje gradual (máx. 8 m, a ≥ 75 m del sendero, Hito 7 sin tocar) calculado con la línea de visión
  de la cámara de juego hacia la cumbre del macizo glaciar (`AmbientarPunaPrueba.Abra`).

**Rocas: solo modelos Kenney** (`Terceros/Kenney_NatureKit/Modelos/`, sin modificar los FBX). Las 438 rocas y piedras de la
ambientación son instancias de `stone_tallA`, `rock_tallA`, `stone_tallB`, `rock_largeC`, `rock_largeE`, `stone_largeA`,
`stone_smallTopA`, `stone_smallFlatA`, `stone_smallFlatB` y `rock_tallE`, con escala uniforme y materiales propios asignados por
instancia: `Diseno/Bloque_Roca` (cuerpo) y `Diseno/Bloque_Liquen` (parte superior y algunas variantes). Collider convexo solo en
piezas de ≥ 1,4 m de alto o ≥ 2,5 m de ancho; las piedras pequeñas no tienen collider. La ambientación ya no usa las mallas
propias `Puna/Mallas/Malla_Roca_*` ni `Diseno/Malla_Bloque_*` (siguen existiendo y las usan otras partes del proyecto).

**Flora decorativa.** Todos los objetos empiezan por `Decor_` (nunca `Quenua`, `Ichu` ni `_ichu`): no cuentan para
`SectoresZona` ni `GuiaEspecies`. Reutiliza recursos del proyecto: `Ichu_Proto_0-3` + `Ichu_Proto/Ichu_*`,
`Quenual_Proto_0-3` + `Quenua_Proto_*`, `Laderas/Mallas/Malla_Cojin` + `Planta_Cojin`,
`Puna/Mallas/Malla_Laguna` + `Laguna_Turquesa` (ojos de agua; Kenney no trae agua). No se modifica ningún material.

**Holotna en `Carlos_ArtTest`.** Lo de Holotna que formaba parte de esta ambientación se sustituyó en su misma posición por
recursos versionados (raíz nueva, grupo `Sustitutos_Holotna`) y los originales quedaron **desactivados, no borrados**
(141 instancias: `PRUEBA ARTÍSTICA HOLOTNA` → rocas, piedras, arbustos, pasto, flores y los dos `Tree01`;
`AGUA Y GLACIAR` → `Orilla_Rocas` y `Morrena_Laguna`). Siguen referenciados en la escena: sin el paquete aparecen como
prefabs faltantes pero no se ven. Si se vuelven a ejecutar `★ Crear prueba visual Holotna` o `★ Mejorar agua y glaciar`,
se recrean y hay que repetir la ambientación.

---

# Ambientación de Laderas (`Carlos_Laderas_ArtTest`, 14-11-2026)

Escena de prueba `Escenas/Pruebas/Carlos_Laderas_ArtTest.unity`: copia de `Zona2_Laderas.unity` (escena de Jhovani, **no se
modifica**). Conserva hitos, residuos, fauna, guía, HUD y salida. Menú `Guardianes → Pruebas → Laderas: ★ Ambientar
Carlos_Laderas_ArtTest` (scripts `Scripts/Editor/AmbientarLaderasPrueba*.cs`); repetirlo solo reconstruye la raíz
`=== AMBIENTACIÓN LADERAS (prueba) ===`. `Laderas: verificar ambientación` comprueba agua, sendero, vizcachas, hitos y glaciar.

**Terreno propio.** La escena usa `PruebaArte/Laderas/Terreno_Laderas_ArtTest.asset` (Terrain y TerrainCollider).
Cada ejecución restaura alturas y pintura desde `Laderas/Terreno_Laderas.asset`, que solo se lee, y vuelve a tallar el cauce
y a pintar la copia. Capas propias en `PruebaArte/Laderas/Terreno/` (`Laderas_P_*`), que solo referencian texturas existentes;
ya no se usa `Laderas/Roca_Pintada.png` (sus líneas parecían curvas de nivel).

**Arroyo A.** Sale al pie del dique y baja por el cauce del aluvión (camino de menor coste que evita bloques, hitos, residuos y
vizcachas), 2–3 m de ancho, caudal reducido e intermitente junto al Hito 3, pozas, pasos de piedras planas y poza final
(el valle no tiene salida al sur). Malla `PruebaArte/Laderas/Mallas/Arroyo_A.asset`, material propio
`PruebaArte/Laderas/Materiales/Arroyo_Laderas_Prueba.mat` (copia de `Diseno/Arroyo_Deshielo.mat`, que no se toca).

**Rocas y flora.** Solo modelos Kenney ya versionados (sin tocar los FBX) con `Diseno/Bloque_Roca` y `Diseno/Bloque_Liquen`:
morrenas, canchales, pedregal del valle y roquedales alrededor de las 7 vizcachas (sin rocas de más de 0,35 m a menos de
9,5 m de su posición; `Vizcacha.cs` sin cambios). Flora `Decor_*` con `Ichu_Proto_*`, materiales de ichu de la Puna y
`Malla_Cojin` + `Planta_Cojin`: no cuenta para especies ni misiones.

**Desactivado, no borrado** (solo en la escena de prueba): `=== LADERAS (generado) ===/Rocas_Canchal` y
`=== DISEÑO LADERAS (generado) ===/Arroyos_Deshielo/Desague_Laguna` y `Lecho_Desague` (lámina flotante en la falla).
No depende de Holotna.
