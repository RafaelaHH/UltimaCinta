# Auditoría de modelos

## Edición Bestiario · 30/11/2026

Los cuatro prefabs de enemigo cargan los FBX originales de `Assets/Resources/Taller`. El Ghoul tiene 1.520 triángulos, el Espectro 1.560, el Vampiro 1.514 y el Poltergeist 1.540. Cada figura tiene once huesos y catorce acciones de Blender. Los nuevos modelos, las once ofrendas, el armonio, el selector y la mano comparten una paleta de nueve materiales sin texturas externas. Las mallas y animaciones se generaron para Última Cinta. Los cuatro ZIP aportados sirvieron de referencia temática y sus recursos no se distribuyen.

El archivo editable es `ArtSource/Bestiario.blend` y la vista del reparto está en `Docs/Bestiario.png`. Las figuras se exportan en metros con el origen a la altura del suelo. El avatar de red conserva su cápsula y su agente de navegación. El armonio emplea una caja de colisión independiente de la escala FBX. La rueda de cada canal gira sobre un pivote independiente y tiene un disparador de interacción propio. Para reproducir las mallas y las acciones, ejecutar Blender en segundo plano con `--factory-startup --python Tools/taller_blender.py`. Para rehacer el archivo editable, usar `Tools/mostrar_bestiario.py`.

## Historial de noviembre

Revisado en `Assets/Generated/`, `Assets/Prefabs/Generated/` y `Assets/Scenes/Mansion_Generated.unity` el 17/11/2026. La lista anterior decía “pendientes”, pero los FBX y elementos de escena ya existen.

| Requisito | Estado | Ubicación / uso |
|---|---|---|
| Ghoul | Disponible y asignado | `Assets/Generated/Fantasmas/Ghoul.fbx` → `Assets/Prefabs/Generated/Fantasmas/Ghoul.prefab` |
| Vampiro | Disponible y asignado | `Assets/Generated/Fantasmas/Vampiro.fbx` → `Assets/Prefabs/Generated/Fantasmas/Vampiro.prefab` |
| Poltergeist | Disponible y asignado | `Assets/Generated/Fantasmas/Poltergeist.fbx` → `Assets/Prefabs/Generated/Fantasmas/Poltergeist.prefab` |
| Espectro | Disponible y asignado | `Assets/Generated/Fantasmas/Espectro.fbx` → `Assets/Prefabs/Generated/Fantasmas/Espectro.prefab` |
| Sal, campana, vela negra, espejo roto y crucifijo | Disponibles | `Assets/Generated/Ritual/` |
| Ajo, estaca, incienso, agua bendita, amuleto y vela blanca | Disponibles y referenciados | `Assets/Generated/Herramientas/` y assets de `Assets/Scripts/Data/RitualItems/` |
| Camcorder, diario, libro de escritura, medidor EMF y termómetro | Disponibles y referenciados | `Assets/Generated/Herramientas/` y `Assets/Generated/KeyItems/` |
| Modelos de jugador (4) | Disponibles, importados como mallas estáticas | `Assets/Generated/Jugadores/`; asignados como variantes visuales del jugador de red |
| Generador, armario, cama y camioneta | Disponibles y colocados | `Assets/Generated/Herramientas/` y `Mansion_Generated.unity` |
| Círculo de piedra y módulos de la mansión | Generados en escena | `Assets/Scenes/Mansion_Generated.unity`, por `Assets/Editor/MansionGenerator.cs` |
| Puertas con cerradura y mobiliario | Generados en escena | `Assets/Scenes/Mansion_Generated.unity` |

## Pendientes detectados

- No falta ningún modelo del inventario original por archivo.
- `Assets/Generated/Fantasmas/Fantasma.fbx` está sin asignar; parece un modelo genérico de respaldo.
- `Assets/Generated/Fantasmas/Nuevos/Ghoul.fbx` y `Vampiro.fbx` también están sin asignar. Los prefabs usan las versiones de la carpeta principal. Hay que comparar su aspecto en Unity antes de sustituirlos; el inventario solo puede confirmar que existen, no su calidad visual.
- La lista no confirma que cada mesh tenga materiales, escala, orientación y silueta correctas dentro del juego. Esa comprobación visual queda pendiente porque no se abre el Editor desde esta tarea.
- Los cuatro modelos de jugador se importaron desde los FBX entregados por el usuario. No generé nuevos FBX en Hunyuan3D; tampoco validé visualmente materiales, escala o deformación dentro de una partida.


## Camioneta V2-02

- Revestimiento, nervaduras, juntas, estantes, mesa, gabinete, rótulo y canaletas generados por el proyecto. Las colisiones de paredes, piso y rampa conservan la geometría de circulación.
- Los estantes reutilizan los modelos propios de herramientas y ofrendas del catálogo. El fusible y el frasco de pastillas conservan representación procedural.
- El tablero de operaciones deriva los planos de los pisos de la escena y muestra cordura y existencias. El monitor de grabaciones conserva el feed y la reproducción locales.
# Ambientación V2-03

- `Assets/Generated/MansionMaterials/V203/` contiene los materiales de la mansión, la textura de baldosas creada por el generador y una losa con materiales separados para la cara superior y el cielo raso.
- `MansionAmbientPass` crea zócalos, frisos, conductos y ventanas tapiadas sobre tramos macizos de muro. Reutiliza `maceta.fbx` en el porche. Son piezas decorativas estáticas sin interacción ni colisión activa.

## Rigs y animaciones V2-04

- `Assets/Generated/Fantasmas/Animacion/` conserva la malla y el material de cada modelo propio. Cada prefab tiene una malla ponderada, un esqueleto de 11 huesos y un Animator con 11 clips. Los clips incluyen acecho, locomoción, giro, búsqueda, ataque, recuperación, aparición, arrastre y levantamiento.
- `Assets/Generated/Jugadores/Animacion/` contiene los cuatro rigs de avatares remotos. Usan reposo, marcha, carrera y marcha agachada, seleccionados a partir de la postura y el movimiento replicados.
- **Tools → UltimaCinta → V2 → Generar animaciones de fantasmas** actualiza los rigs y clips de los cuatro enemigos y los avatares remotos.
