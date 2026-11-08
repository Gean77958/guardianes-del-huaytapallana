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
