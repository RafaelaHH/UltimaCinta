# Última Cinta — Reglas para Codex (V2: terror cooperativo)

Juego de terror 3D en primera persona para Windows. Referencias de experiencia: Phasmophobia (investigación, cooperación, cacerías y muerte) y Outlast (camcorder, tensión y metraje encontrado). No copiar modelos, mapas, sonidos, marcas ni interfaces de esos juegos. Mantener identidad propia. Una partida admite 1–4 jugadores, con cuatro plazas reales y modo individual funcional; el objetivo principal es una experiencia cooperativa aterradora para cuatro personas.

## Stack y ubicación

- Unity + URP + Input System. Verificar `ProjectSettings/ProjectVersion.txt` antes de ejecutar cualquier comando: la guía anterior indica 2022.3.62f2 y el historial registra 6000.5.6f1. Usar la versión real instalada que corresponda al proyecto, sin migrarlo automáticamente.
- C#, Photon Fusion 2 en **Shared Mode**, Windows (PC).
- Repo: https://github.com/RafaelaHH/UltimaCinta.git
- Ruta local registrada: `D:\2026-II\REALIDAD VIRTUAL\ULTIMACINTA\My project`. Verificar que sea la raíz real y entrecomillar rutas con espacios.

## Fuente de verdad y cambios de alcance

1. `Docs/PLAN_MEJORAS_V2.md` y la checklist V2 al inicio de `PROGRESS.md` mandan sobre las reglas de diseño anteriores que contradigan esta mejora.
2. Leer el GDD y los documentos de `Docs/` (plano, arte, inventario de assets, audio y pruebas multijugador). El GDD sigue vigente en todo lo no modificado expresamente.
3. La sesión normal admite 1–4 jugadores; un único enemigo elegido al azar por partida; no respawn de vivos tras morir; enemigos confinados a la casa; equipamiento, consumibles y objetos rituales empiezan en la camioneta. Las llaves de progresión se encuentran encima de las cajoneras de la mansión. Las evidencias y decoraciones sí pueden estar dentro de la casa. Los objetos que un jugador lleve, use o suelte allí son una excepción legítima.
4. Mantener la camcorder como medio principal para ver al enemigo mientras se está vivo, con excepciones deliberadas para efectos de muerte y percepción espiritual; preservar diario, cinco evidencias, cuatro tipos, cordura, reloj, ritual y victoria/derrota. Desbloquear los accesos con las llaves que se encuentran en la mansión.

## Reglas de implementación

1. Trabajar en orden, una fase V2 a la vez. Implementar de verdad código, assets, prefabs, escenas y configuración, no limitarse a proponer. No avanzar si una dependencia crítica falla. La revisión manual del usuario sigue siendo la puerta de aceptación de cada fase; las pruebas automatizadas no la sustituyen. Registrar pendientes reales y no fingir resultados.
2. Antes de tocar archivos, revisar `git status`, cambios locales y estructura existente. No revertir trabajo ajeno, borrar recursos sin comprobar referencias, hacer resets destructivos ni reescribir el proyecto desde cero. Mantener cambios acotados, reutilizar componentes y conservar GUID/metas de Unity cuando sea posible.
3. Clases pequeñas, legibles, con responsabilidades claras. Datos en ScriptableObjects. Nunca poner números de balance en código: velocidades, tiempos, distancias, frecuencias, cantidades y umbrales en `GameConfig`/configuraciones de datos correspondientes.
4. Verificar APIs reales de Photon Fusion 2 en `Assets/Photon/` y paquetes instalados. En Shared Mode, separar autoridad del avatar local y autoridad de estado de IA/reloj/mundo. No usar patrones de Host Mode sin verificar. Operaciones compartidas autoritativas, idempotentes y sincronizadas; cámaras/UI/input exclusivamente locales. Mantener traspaso de autoridad cuando salga el creador.
5. No depender de un prefab/escena de pruebas en partidas normales. Separar flags de QA, sorteo forzado, noche acelerada y producción. No exponer secretos, App IDs privados ni tokens en logs o commits.
6. Mantener herramientas de generación reproducibles e idempotentes. Si se modifica un generador, regenerar y comprobar la escena real utilizada en la build, no solo una escena auxiliar. Registrar assets, licencias, pivotes, escalas, colisiones, rig, animaciones y referencias. Modelos propios mediante Hunyuan3D y procesamiento en Blender si está disponible; se permiten geometría modular y recursos originales generados localmente. No importar modelos de terceros sin autorización. Audio de terceros solo con licencia compatible documentada.
7. Usar los recursos locales disponibles y autorizados (Unity batchmode, Blender en consola, scripts de generación, herramientas de QA). La guía previa prohíbe abrir el Editor interactivo: mantener esa restricción salvo autorización expresa. Si faltan permisos, software, modelo, servicio o prueba humana, indicar el bloqueo y dar pasos concretos; no afirmar que se ejecutó algo que no se pudo ejecutar.
8. Antes de entregar cada fase, compilar y ejecutar pruebas pertinentes; comprobar referencias faltantes, errores y regresiones. Entregar rutas de archivos modificados, comandos reales, logs, resultados esperados/observados y pasos manuales numerados. Capturas o vídeo si se pueden obtener realmente.
9. Actualizar `PROGRESS.md` durante el trabajo. Marcar `[x]` únicamente tras implementar y verificar la tarea; distinguir compilación, QA automatizado y aceptación humana. Mantener historial V1 y pendientes. Un commit en español por tarea o fase concluida; push a origin al cerrar una fase aceptada, según la regla original. No publicar credenciales ni binarios innecesarios.
10. No agregar paquetes ni refactors ajenos a la V2; cualquier dependencia necesaria debe justificarse y respetar la versión de Unity y las licencias. Proteger el rendimiento para cuatro jugadores.

## Skills del proyecto

Usar las skills existentes de `.agents/skills/` cuando apliquen: `phase-workflow`, `unity-compile-check`, `unity-editor-handoff`, `unity-csharp-conventions`, `fusion2-shared-mode`, `ultima-cinta-design`. Si alguna está ausente, documentarlo y aplicar el procedimiento equivalente sin inventar resultados.

## Definición de éxito

Cuatro clientes reales pueden aparecer en la camioneta, moverse, salir, investigar, ser perseguidos, morir y seguir como espíritus sin bloqueos ni duplicados. La mansión se percibe como una vivienda habitada y abandonada, los cuatro enemigos son diferenciados, animados y peligrosos, los sustos varían y el ritual puede completarse. Compilar no significa que el juego dé miedo ni que sea jugable: eso requiere pruebas humanas.
