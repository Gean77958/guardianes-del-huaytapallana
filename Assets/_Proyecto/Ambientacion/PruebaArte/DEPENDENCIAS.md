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

**Modelos usados (11, formato FBX):**

- Nature Kit (`Modelos/`): `platform_stone`, `stone_largeA`, `stone_smallTopA`, `stone_smallFlatA`,
  `stone_smallFlatB`, `stone_tallA`, `fence_simpleLow`.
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
