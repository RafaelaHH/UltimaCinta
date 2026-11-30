# Última Cinta

Juego de terror cooperativo 3D en primera persona para PC (Windows), inspirado en la tensión de la investigación paranormal y el metraje encontrado. Una mansión, una entidad elegida al azar y hasta cuatro investigadores que deben identificarla y expulsarla antes del amanecer.

## Estado del proyecto

V1 cuenta con sistemas implementados y una build previa; V2 está planificada, no terminada. Se reportaron regresiones de movimiento online, cuatro plazas, ambientación e IA enemiga. Consultar la checklist y evidencias antes de considerar una función validada.

## Diseño objetivo V2

- 1–4 jugadores simultáneos, modo solo y cooperativo mediante Photon Fusion 2 Shared Mode.
- Camioneta segura con todo el equipamiento inicial y cuatro spawns.
- Mansión de cuatro niveles con ambientes diferenciados y rutas de escape.
- Ghoul, Vampiro, Poltergeist y Espectro: un enemigo por partida, aleatorio, con comportamientos y evidencias diferenciados.
- Camcorder, cinco evidencias, diario compartido, cordura, noche de 22:00 a 06:00 y ritual.
- Eventos paranormales, objetos físicos rompibles, screamers, cacerías y muerte con manos animadas; modo espíritu para jugadores muertos.

## Desarrollo

Unity + URP + Input System + C#. Verificar la versión exacta en `ProjectSettings/ProjectVersion.txt`. Usar Photon Fusion 2 instalado en el proyecto. No migrar Unity sin autorización.

1. Abrir la raíz del proyecto en Codex o el entorno de desarrollo local.
2. Leer `AGENTS.md`, `PROGRESS.md` y `Docs/PLAN_MEJORAS_V2.md`.
3. Revisar GDD y documentación de `Docs/`.
4. Implementar la primera fase pendiente, compilar y probar según criterios; aceptar antes de avanzar.
5. Para probar multijugador, consultar `Docs/PruebaMultijugador.md` y el protocolo actualizado al cerrar V2-01.

## Documentación

- `AGENTS.md`: reglas de implementación y prioridades.
- `PROGRESS.md`: checklist V2 activa e historial V1.
- `Docs/PLAN_MEJORAS_V2.md`: especificación completa y criterios de aceptación.
- `Docs/`: GDD original, plano, dirección visual, inventario de modelos, audio y QA.

## Build

La build V1 documentada se encuentra en `Builds/PhaseSix/UltimaCinta.exe` si sigue presente localmente. No se ha generado la V2 al crear estos documentos. Registrar la nueva build y comandos reales en PROGRESS.md después de validarla.
