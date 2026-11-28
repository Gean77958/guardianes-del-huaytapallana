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

- **GDD (Figma):** https://www.figma.com/board/lKB2WIJBXjNRSHtjMzERI4/GDD---Guardianes-del-Huaytapallana?node-id=0-1&p=f
- **Tablero Trello:** https://trello.com/b/0HnpdzAJ/guardianes-del-huaytapallana-desarrollo-del-videojuego-3d
- **Build jugable:** Esta en desarrollo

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
| Menu_Inicio | avnce un 80%(Jhovani ) |
| Zona1_Puna | avnace un 90% (gean)|
| Zona2_Laderas | avnce un 88% (gean) |
| Zona3_Glaciar | avance un 90% (Jhovani)|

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
