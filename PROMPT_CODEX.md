# Prompt para Codex — implementación de Última Cinta V2

Trabaja directamente sobre mi proyecto Unity existente Última Cinta, en la raíz local del repositorio. No crees un proyecto nuevo ni te limites a darme recomendaciones. Quiero que implementes de verdad todos los cambios de la V2, incluyendo código, prefabs, escenas, configuración, modelos, materiales, animaciones, efectos, sonidos y pruebas según corresponda.

Lee primero `AGENTS.md`, `PROGRESS.md`, `Docs/PLAN_MEJORAS_V2.md`, el GDD y los demás documentos de `Docs/`. La especificación V2 actualiza las reglas incompatibles del GDD. Comprueba `ProjectSettings/ProjectVersion.txt`, Git, los scripts, las escenas y los assets reales antes de tocar nada. Reutiliza lo que funciona. No inventes APIs, no borres mis cambios ni migres Unity sin permiso.

Lo principal es que el juego dé verdadero miedo, como la experiencia cooperativa de Phasmophobia, con la camcorder y la identidad de Última Cinta. No quiero una casa vacía y oscura con un modelo estático lento. Quiero una casa creíble, eventos impredecibles, tensión, persecuciones, sustos, screamers y enemigos que realmente ataquen. No copies recursos de otros juegos.

Prioridades obligatorias:

1. Arregla primero el movimiento online y el sistema de cuatro jugadores. Cada persona controla su propio avatar, con cuatro spawns distintos en la camioneta, sin duplicados, bloqueos ni respawn involuntario. Probar 1, 2, 3 y 4 clientes y rechazar al quinto.
2. Reconstruye la camioneta por dentro y haz que se vea realista. Cuatro personas deben poder circular y equiparse simultáneamente. Todas las herramientas, consumibles, llaves portátiles y objetos rituales empiezan dentro. Nada de suministros iniciales dispersos por la casa. Ajusta la progresión y mantén la camioneta segura.
3. Mejora la mansión completa de cuatro niveles y 31 recintos, usando Willow Street House como referencia conceptual de distribución. Decora todos los cuartos, añade muebles y detalles, materiales realistas, iluminación, rutas alternativas, escondites y colisiones correctas. Genera o mejora los modelos propios necesarios.
4. Mejora los cuatro enemigos. Selecciona uno aleatoriamente por partida, también en solo. Corrige el enemigo siempre agachado, rig y animaciones reales, velocidad, detección, persecución, búsqueda y ataque. Que no salgan de la mansión ni atraviesen el piso. Solo habilidades sobrenaturales intencionales para el Espectro. Preserva sus evidencias.
5. Implementa terror dinámico: objetos que caen y se rompen, puertas, luces, apagones, apariciones, sombras, espejos, pasos falsos, susurros, respiraciones, screamers y eventos personales/compartidos. Varía su frecuencia y no abuses de sustos repetidos. Sincroniza eventos físicos.
6. Implementa cacerías letales y muerte en primera persona: interferencia, manos sobrenaturales animadas que cubran los ojos, screamer y fundido. El jugador deja cuerpo/equipamiento y pasa a ser un fantasma controlable que puede observar a sus compañeros y atravesar paredes interiores sin caer al vacío, sin volver a vivir ni completar el ritual.
7. Mejora el audio espacial, iluminación, camcorder, HUD, efectos, accesibilidad, rendimiento y balance para solo y cuatro jugadores. Conserva los sistemas esenciales: diario, cinco evidencias, cordura, reloj y ritual.
8. Prueba todo, actualiza la documentación y genera una build Windows nueva cuando corresponda. No digas que cuatro jugadores funcionan si solo probaste dos. No declares que el juego da miedo sin pruebas humanas.

Sigue todas las subtareas y criterios de `PROGRESS.md` y `Docs/PLAN_MEJORAS_V2.md`, no solamente este resumen. Usa los permisos y herramientas locales realmente disponibles: Unity batchmode, Blender por consola, generación de assets propios, scripts y pruebas. Si necesitas intervención manual o un servicio no accesible, documenta el bloqueo y los pasos exactos. Respeta la restricción de AGENTS.md sobre abrir el Editor interactivo. No uses modelos de terceros sin autorización; documenta licencias de audio.

Trabaja una fase a la vez, empezando por V2-01. Implementa y verifica la fase, actualiza la checklist, entrega los archivos modificados y las pruebas ejecutadas, y respeta la aceptación manual prevista en AGENTS.md antes de avanzar. Si una prueba no pudo ejecutarse, déjala pendiente. No marques nada como hecho solo por compilar.

Empieza ahora: revisa el repositorio local, reproduce y diagnostica el fallo del multijugador y aplica las correcciones de V2-01. No te quedes en el diagnóstico. Al concluir entrega resultados verificables, pasos manuales para mi prueba y la siguiente fase pendiente. El objetivo de este plan es completar las ocho fases, no únicamente V2-01.
