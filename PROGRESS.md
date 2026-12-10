# PROGRESS — Última Cinta

## Orientación y objetos sueltos

El minimapa destaca en morado la sala de la pieza revelada al rebobinar y señala el escondite con un punto azul. Las cartas pendientes y las estaciones cooperativas también destacan en su planta. Los objetos recogibles, soltados o lanzados usan LooseItems para que el controlador de movimiento los atraviese.

## Inicio de la investigación y altares

La guía de la camioneta aparece al comenzar cada partida. Cada investigador recoge primero la linterna mientras haya existencias, la enciende con F y revisa el monitor con E. El diario indica que ambos altares se encienden con E, en orden, y que cada investigador debe seguir apuntando a su vela durante la cuenta.

## Dificultad automática por tamaño inicial del grupo

El lobby utiliza el número de participantes al comenzar. Con dos o tres se leen las tres cartas y se completa una ronda de altares. Con cuatro se habilitan cuatro rondas y la galería. El balance usa la columna de configuración del tamaño del grupo.

## Archivo por tamaño del equipo · 09/12/2026

Con dos o tres participantes, las tres cartas distintas habilitan una ronda de altares. Campana primero y Pozo después. Dos investigadores mantienen E durante 10 segundos para abrir el archivo. Con cuatro se conserva la ruta completa.

## Rescate en la prisión y paso espectral · 09/12/2026

En la partida normal, la autoridad sortea un jugador fantasma únicamente con cuatro participantes iniciales. Con uno a tres se mantiene el enemigo de IA. Las puertas aún cerradas con llave se abren localmente para el fantasma y se cierran a los 3 s. Un investigador necesita abrirlas con su llave.

El primer agarre por investigador activa una minijaula de 8 s. En el segundo, la autoridad elige una sala distinta con ruta transitable, priorizando la separación del grupo. El cautivo viaja vivo a la jaula grande. Un compañero va a la sala indicada y pulsa las tres flechas del cerrojo. Un fallo reinicia la secuencia. Si nadie vivo está libre, el cautivo también puede resolverla. Después del rescate hay 4 s de protección. Solo un agarre posterior permite matar con clic derecho.

Unity compiló la build Windows. Cuatro clientes confirmaron la puerta privada, la minijaula, el traslado con vida, el rescate por otro investigador y la muerte tras el tercer agarre en Logs/fantasma-662d1301. Las pruebas de plantilla de uno, dos y tres jugadores pasaron en Logs/fantasma-1904dcb6, Logs/fantasma-41a16504 y Logs/fantasma-9f15c510. La apariencia de la jaula queda para revisión humana. La prueba sin gráficos registró una excepción gráfica de Unity en un cliente.

## Transporte de cautivos, sustos y tiza · 09/12/2026

- La primera pulsación de agarre retiene a una persona consciente hasta 14 s. Al caminar, su cápsula sigue al captor dentro del área transitable. Una segunda pulsación durante el mismo agarre la deposita en una jaula durante 8 s. La cuenta de capturas pertenece a cada investigador y la liberación conserva su margen de 4 s.
- El clic derecho afecta a la persona retenida. En el primer agarre pierde cordura. En el segundo agarre independiente, solo la orden explícita de daño causa la muerte. La parálisis interrumpe el transporte y este bloquea el teletransporte.
- R provoca un susto dirigido a investigadores cercanos y visibles. Respeta la opción de sustos reducidos. B invoca frío, hipnosis, acecho o presión según la entidad. Sustituye al objeto Nudo de la versión anterior. El diario explica los alcances y la recuperación. El agua bendita de los investigadores sigue disponible.
- Al morir, tras el plazo de GameConfig, se oculta el cuerpo y se dibuja una silueta blanca en el suelo. La marca conserva el punto y orientación de la muerte.
- Implementación en `GhostWorldController.Haunting.cs`, `GhostWorldController.Possession.cs`, `GhostWorldController.Traps.cs`, `NetworkPlayerAvatar.cs`, `DeathOutline.cs`, `GhostCameraInterference.cs`, `GhostJournal.cs`, `SanityController.cs` y `GameConfig.cs`. QA en `PossessionProbe.cs` y `Tools/probar_fantasma_jugable.ps1`.

Unity compiló las tres escenas para Windows con salida 0 en `Logs/presencia-final.log`. Los dos clientes de `Logs/fantasma-08711cf3` verificaron el susto, la ralentización, el transporte con vida, la jaula, la liberación, la segunda captura y la aparición de la marca después de la muerte explícita. La prueba sin gráficos registró una excepción de búfer gráfico en el investigador. La apariencia de la tiza y la intensidad del susto quedan para revisión visual. ZIP de Descargas comprobado con 330 archivos.

## Avisos del fragmento y la jaula · 09/12/2026

El HUD del fantasma remite al diario con J hasta recoger el fragmento. Al obtenerlo muestra el agarre con clic y los controles B/T. El HUD del cautivo calcula los segundos restantes desde el instante de liberación que replica el mundo y retira el contador al salir. Las reglas de captura y sus tiempos se conservan.
Archivos de implementación: `Assets/Scripts/Player/NetworkPlayerAvatar.cs` y `Assets/Scripts/Ghost/GhostWorldController.Traps.cs`. La prueba de dos clientes en `Assets/Scripts/UI/PossessionProbe.cs` distingue la indicación inicial, el desbloqueo, la cuenta descendente y la liberación.

Unity compiló las tres escenas con salida 0 (`Logs/avisos-captura-build.log`). Prueba ejecutada con `./Tools/probar_fantasma_jugable.ps1`; ambos clientes pasaron en `Logs/fantasma-d673be0c`. ZIP de Descargas actualizado con 330 archivos verificados. Pendiente la valoración humana de claridad.

## Capturas y trampas de suelo

- El fragmento habilita el agarre. La primera captura de un investigador crea una jaula en su posición durante 8 s. La liberación da 4 s de protección frente a otra captura. La siguiente captura de ese mismo investigador causa su muerte.
- B coloca un nudo espectral. Q con el agua bendita seleccionada coloca un charco helado. Cada efecto afecta al bando contrario y reduce su velocidad al 45 % mientras lo pisa. El frasco es reutilizable, cada bando puede recolocar su trampa a los 10 s y cada trampa desaparece a los 30 s. El agua también frena la locomoción de la IA.
- La luz ambiental de la vista espectral se elevó ligeramente. Los modelos se reproducen con Blender en segundo plano mediante `Tools/trampas_espectrales.py`. El diario del fantasma incluye los controles nuevos y los investigadores ven un aviso durante el encierro.

- Unity compiló las tres escenas con salida 0 en `Logs/trampas-build.log`. Ambos clientes de `Logs/fantasma-87e159a3` comprobaron las dos zonas activas, la primera captura con vida, la liberación y la muerte posterior. ZIP de Descargas con 330 archivos verificados. Pendiente valoración humana del equilibrio y prueba del charco ante la IA.

## Puertas, diario y movimiento espectral · 08/12/2026

- El cliente que acciona la puerta recibe la confirmación dirigida por la autoridad. Los demás siguen viendo la hoja moverse y oyendo el mecanismo. El fantasma puede abrir una cerradura sin llave y la cerradura conserva su estado para el siguiente investigador.
- El diario espectral usa el retrato de la entidad, muestra el sello asignado, el estado del fragmento, el traslado y la expulsión. La iluminación ambiente azul grisácea se configura en GameConfig y se aplica solo a la vista del fantasma.
- Blender 5.3 regeneró los cuatro FBX de partida, con 14 acciones por entidad. La marcha baja los hombros, alterna brazos y piernas, flexiona la rodilla en la fase de vuelo y mueve la parte inferior de las túnicas. Los dos controladores usan el mismo reposo erguido. El archivo de autor original se conserva.
- Generación desde la raíz con `blender -b -t 4 --python-exit-code 2 -P Tools/bestiario.py -- --motion`. Validación y build de Windows con Unity 6000.5.6f1 en batchmode y `-executeMethod UltimaCinta.Editor.BestiaryImport.BuildSpectralMotion -buildOutput Builds/Fantasma-Jugable/UltimaCinta.exe`. Prueba de apertura sin llave y notificación individual en `Tools/probar_fantasma_jugable.ps1`.

- Unity compiló las tres escenas y validó reposo, marcha, carrera y acecho en los cuatro prefabs. Registro en `Logs/puertas-marcha-final.log`. En `Logs/fantasma-8b23ad8e` ambas instancias vieron la puerta abierta con la cerradura intacta. El fantasma recibió una confirmación y el investigador recibió cero. Se verificaron 330 archivos del ZIP y se abrió la sala de cuatro ventanas `fantasma-9e0cec3d`. Queda la valoración humana de la oscuridad y la marcha.

## Fantasma jugador y ritual · 08/12/2026

- El sorteo normal se mantiene para 2–4 participantes. Solo con cuatro aparece además un enemigo IA de otro tipo. Su navegación, detección y ataque son independientes. Los investigadores identifican y expulsan al fantasma jugador. La IA permanece en la casa durante la extracción.
- El fantasma tiene visión propia, cuerpo de su tipo, diario exclusivo, fragmento físico en uno de los tres sellos, teletransporte interior con aviso y recuperación de ataque. La autoridad de mundo comprueba rol, proximidad al sello, protección, alcance y obstáculos antes de aceptar acciones.
- Los sellos ya no habilitan la salida por sí solos. Se conserva la secuencia de evidencias, cinta, ofrendas, velas, ritual y extracción. El equipo mantiene protección con sal o crucifijo.
- Archivos principales en `Assets/Scripts/Ghost/GhostWorldController*.cs`, `GhostJournal.cs`, `GhostAgent.cs`, `Player/NetworkPlayerAvatar.cs`, `Interaction/ArchiveInscription.cs`, `Interaction/PlayerInteractionController.cs`, `Data/GameConfig.cs`, `UI/TapeObjectives.cs`, `UI/GameEndScreen.cs` y `UI/PossessionProbe.cs`. Lanzador reproducible en `Tools/probar_fantasma_jugable.ps1` (dos clientes de prueba o cuatro ventanas con `-Demo`).
- Unity 6000.5.6f1 compiló Bootstrap, Lobby y Mansion_Generated con salida 0. Registro en `Logs/fantasma-jugable-final.log`. La prueba de dos clientes confirmó traslado, fragmento y muerte en ambos registros de `Logs/fantasma-3b0395eb`. El modo sin gráficos registró una excepción de búfer gráfico sin interrumpir estas comprobaciones. Cuatro clientes visibles conectaron en `Logs/fantasma-7aab9b3d` con el rol del creador forzado solo para la demostración. Se verificó la integridad de los 330 archivos del ZIP antes de sustituirlo en Descargas.
- Pendiente la aceptación humana de visibilidad, sonido de llegada, equilibrio y de una partida completa hasta el ritual y la extracción.

## Llanto de la Llorona (Espectro) · 07/12/2026

- Se recortó la grabación existente de 18,43 s a 2 s con fundido de salida. El enemigo, la evidencia de la cuna y el rebobinado usan el mismo recurso. El controlador deja 25 s de silencio después del sollozo antes de poder repetirlo.
- Prueba con reloj y salida de audio simulados sobre el controlador real. El Espectro emitió el sollozo a los 0 y 27 s y el grito de cacería a los 2 s. Los cambios de estado y los avisos periódicos dentro del intervalo no reiniciaron el llanto. Registro en `Logs/llorona-vg5mz3-audio-qa.log`. Pendiente la escucha en partida.
- Unity 6000.5.6f1 compiló las tres escenas para Windows con salida 0. Comando desde la raíz: `Unity.exe -batchmode -nographics -quit -job-worker-count 4 -projectPath . -executeMethod UltimaCinta.Editor.UltimaCintaGeneratedMansionRestore.BuildMissionsQA -buildOutput Builds/llorona-vg5mz3/UltimaCinta.exe -logFile Logs/llorona-vg5mz3-build.log`. El recurso importado mide 2,064 s. Se verificaron por SHA-256 los 331 archivos del ZIP antes de reemplazar `Descargas/Ultima Cinta.zip`.

## Orientación y grabación de evidencias · 03/12/2026

- HUD y minimapa comparten el objetivo de investigación. La flecha blanca orientada representa al investigador y el círculo azul señala la estación activa. El encabezado indica sala y planta, y la leyenda indica el piso de las pistas que están en otro nivel. El monitor, el diario y las tareas explican R para grabar y E para medir, con N para las lecturas ópticas.
- Compilación de los dos ensamblados con Roslyn de Unity 6000.5.6f1, salida 0. Verificación de las cinco estaciones activas en Mansion_Generated.unity en Logs/mapa-estaciones.txt. InvestigationPlayCheck verifica que la tarea seleccione el espejo inicial y posteriormente cada estación medida. En este intento el Editor mantenía abierto el proyecto y el batchmode salió con código 1 antes de Play.

## Cajonera del estudio · 03/12/2026

- La escena contiene tres recogibles en la misma cajonera: llave del primer piso, batería y pastillas. El minimapa nombra el grupo más cercano, indica la tecla y distingue los suministros opcionales. La llave recogida muestra la puerta que abre. El aviso de exploración se actualiza sin tener que salir del estudio.
- Compilación C# de runtime y Editor con Roslyn y referencias de Unity 6000.5.6f1, salida 0. Logs/minimap-Assembly-CSharp.log y Logs/minimap-Assembly-CSharp-Editor.log. FieldRepairsCheck incluye el caso de recogida de la llave. Prueba en Play pendiente por el bloqueo de la instancia interactiva.

## Informe, diario, minimapa y mecanismos · 03/12/2026

- El monitor abre el informe para todo el equipo. El HUD y Misiones comparten el objetivo actual. Las lecturas abren nuevas pistas, la cinta da acceso a la correspondencia y los sellos habilitan la sección ritual.
- Los expedientes usan cuatro siluetas transparentes renderizadas en Blender a partir de las mallas locales. El ritual revela el retrato del ente investigado.
- Minimap por planta con posición y zonas, existencias disponibles, objetos caídos, cartas y pieza de cinta al corresponder.
- Las estaciones de pares tienen cuadro eléctrico, altar y radio. La autoridad del mundo verifica distancia, orden de preparación, canal y mantenimiento simultáneo. La semilla decide qué mecanismo aparece primero. Difícil utiliza dos rondas, Extremo tres y Pesadilla cuatro.
- Unity 6000.5.6f1, batchmode con UltimaCinta.Editor.TapePlayCheck.Run. Logs/campo-final.log, salida 0. Prueba de entrada por el monitor, tres puestos, cuatro siluetas y recorrido de investigación hasta la salida. Build de desarrollo en Builds/Campo-Coop/UltimaCinta.exe (Logs/campo-windows.log). Tools/probar_cinta_cooperativa.ps1 -Player Builds/Campo-Coop/UltimaCinta.exe pasó con cuatro clientes de Photon en el mismo PC; los cuatro registraron etapa=3 en Logs/cinta-5ed9956b5e1c. Esta prueba termina al recuperar la pieza. Queda pendiente jugar los tres mecanismos en pareja y revisar el minimapa en cada planta.

## Dificultad cooperativa · 03/12/2026

- [ ] Fase 1 en revisión. Unity 6000.5.6f1 batchmode, salida 0, sin errores CS. CoopDifficultyCheck.Run 12/12 sobre GameConfig.asset (Logs/coop-difficulty.log). Selector de sala para 2–4, nivel replicado en NightClock. Difícil/Extremo/Pesadilla multiplican drenaje de cordura (1,25/1,5/2), autonomía de cámara (85/65/45 %) y ritmo de actividad (1,1/1,25/1,4 más 0,1 por vivo adicional a partir del tercero). Un vivo recupera tasas normales sin reponer recursos. Pendiente validar sala, salida del creador y balance humano.
- [ ] Fase 2 en revisi�n. Se reutilizan las tres cartas de la mansi�n. Al leerlas, con dos o m�s investigadores vivos se requieren 2/3/4 enlaces seg�n nivel. Dos personas en s�mbolos diferentes mantienen la interacci�n 10 s. Una interrupci�n reinicia el enlace y da 15/30/45 s de espera. Por debajo de dos investigadores se libera el requisito. No se han construido todav�a cuatro mecanismos distintos de cuadros, altares, radios y espejos.
- Cinem�ticas locales de cartas, sellos, espejo y enlace fallido. Se reutilizan los modelos, las animaciones y las secuencias de rostros locales. Requieren c�mara encendida y sustos sin reducir. Esc, muerte o cacer�a interrumpen la toma. Los espejos muestran una vista trasera invertida al examinarlos.
- Unity 6000.5.6f1: -batchmode -executeMethod ArchiveFilmPlayCheck.Run -logFile Logs/archive-verified.log, salida 0. Captura directa de la cámara en Logs/archive-rear.png. Una corrida anterior terminó antes del muestreo; se fijó el ritmo de QA y se ajustó el encuadre cerca de obstáculos. COOP_CHECK 12/12, ARCHIVE_CHECK 6 estaciones, 6 espejos, 4 fantasmas. ARCHIVE_PLAY PASS crea el inserto de fallo y devuelve la c�mara. Prueba directa en Play, sin clientes remotos. Pendiente verificar con 2�4 personas los enlaces, el relevo de autoridad y el efecto visual completo. Fase 1 publicada en main 7b66dc5 por solicitud expresa.
- [ ] Fases siguientes. Enemigos secundarios en Extremo y Pesadilla sin evidencias falsas, ritual adaptativo y pruebas con 1–4 clientes. El Poseído queda fuera de esta entrega.

## Checklist activa V2 — Terror cooperativo para cuatro jugadores

Fuente: `Docs/PLAN_MEJORAS_V2.md`. Todas las tareas V2 empiezan pendientes: este documento no acredita que se hayan implementado. Los checks de V1 se conservan abajo como historial, no como evidencia de la build actual. Las regresiones reportadas vuelven a abrir la validación correspondiente.

Estados: `[ ]` pendiente o no verificado; `[x]` implementado y probado según criterio. Añadir evidencia, comando, ruta, resultado observado y limitaciones al cerrar cada fase. No marcar una prueba manual sin realizarla. Ejecutar una fase a la vez y solicitar aceptación del usuario antes de avanzar, según `AGENTS.md`.

### Reparto animado de la mansión · V2-15

- Integración de los FBX autorizados de `Arte/Bestiario/Enemigos.zip` sobre las rutas de modelo que usan los fantasmas de producción. Cada figura aporta atlas de piel, ojos y tres niveles de detalle.
- Cuatro primeros planos filmados desde los Blender del reparto. Cada secuencia tiene ocho fotogramas y fondo transparente para conservar la habitación detrás de la aparición. El diario usa retratos del mismo reparto.
- [x] `UltimaCinta.Editor.BestiaryImport.Prepare` verificó los tres LOD, materiales URP, huesos, 14 clips, retratos y hojas de ocho fotogramas en los cuatro prefabs de producción. Al enlazar cada controlador, se muestrearon Vigilar, Cubrir y Sobresalto y se compararon sus vértices deformados frente a Idle. Log en `Logs/bestiario-integracion.log`.
- [x] Play Mode en `Mansion_Generated`, método `UltimaCinta.Editor.TapePlayCheck.Run`. Se disparó el encuentro del Ghoul en G-DES y se verificaron el refugio, el diario, los cuatro rastros y la extracción. La prueba posiciona al jugador. Log en `Logs/bestiario-partida.log`. Vista animada de las cuatro secuencias en `Logs/bestiario-sustos.gif`.
- [x] Unity 6000.5.6f1 generó `Builds/V2-15-Bestiario/UltimaCinta.exe` con Bootstrap, Lobby y Mansion_Generated. Comando de entrega desde la raíz: `Unity.exe -batchmode -nographics -quit -job-worker-count 2 -projectPath . -executeMethod UltimaCinta.Editor.UltimaCintaGeneratedMansionRestore.BuildMansionBestiary -logFile Logs/bestiario-release.log`. El primer empaquetado agotó el espacio temporal de Burst. Se comprimieron cachés generadas y el reintento terminó con código 0.
- [x] Cuatro procesos de esa misma build entraron en una sala Photon con la IA activada mediante `-ucSpawnGhost`. Tras salir el creador, el segundo cliente asumió la autoridad de la IA. Registros en `Logs/bestiario-15958377a5/player-0.log` a `player-3.log`. El ensayo multijugador comprobó la conexión y el traspaso. El encuentro y los cuatro rastros se comprobaron por separado en Play Mode.
- [ ] Aceptación visual humana dentro de la mansión.

**Cómo probar el reparto**

1. Abrir `Builds/V2-15-Bestiario/UltimaCinta.exe`, iniciar una partida y explorar siguiendo Misiones. Para probar en pareja, crear una sala y unir una segunda instancia desde el lobby.
2. Cuando el diario pida investigar la sala favorita, pulsar N dentro de ella. Con los sustos normales se ve el rostro animado del fantasma sorteado sobre la habitación. Después de «¡CORRE!», usar E en un escondite.
3. Abrir J y consultar Fantasmas. Comparar los retratos con las apariciones en la cámara y observar la postura y la marcha durante una cacería. Para comparar los cuatro primeros planos sin repetir el sorteo, abrir `Logs/bestiario-sustos.gif`.

**Archivos de la fase.** Modelos en `Assets/Resources/Taller/`, prefabs en `Assets/Prefabs/Generated/Fantasmas/`, materiales y atlas en `Assets/Art/Taller/Bestiario/`, primeros planos y retratos en `Assets/Resources/Retratos/`. Producción de las secuencias en `Tools/filmar_bestiario.py`. Importación, validación y build en `Assets/Editor/BestiaryImport.cs`, `TallerSetup.cs` y `UltimaCintaGeneratedMansionRestore.cs`. Presentación en `Assets/Scripts/Ghost/GhostFaceSequence.cs`, `GhostType.cs`, `GhostCameraInterference.cs`, `GhostModelMotion.cs` y `Assets/Scripts/UI/TapeObjectives.cs`. Procedencia y recuentos en `Docs/AssetList.md`.

### Misiones de la mansión · V2-14

- El diario empieza con Misiones y Controles. Las salas orientan al investigador, la visión nocturna revela el rostro y el primer refugio utilizado después de la aparición abre la investigación al equipo.
- Tres cartas físicas cuentan la vida y la muerte de la figura sorteada. Tiempo y evidencias elevan la presión. El ritual intensifica las cacerías, el daño visible de los muros y el desgaste de cordura en interiores.
- [x] Unity 6000.5.6f1 cargó `Mansion_Generated` en Play Mode y comprobó que los 49 marcadores se reconocen dentro de sus salas. Se usó posicionamiento asistido y se invocaron la visión nocturna, el escondite y las cartas en sus componentes reales. La prueba comprobó los cuatro retratos, las grietas, la subida de furia por evidencias y el drenaje adicional de 3,2 puntos/s con el ritual activo. El estado ritual para esta medición se activó desde la prueba. Pasaron los cuatro rastros, el rebobinado y la salida voluntaria. Método `UltimaCinta.Editor.TapePlayCheck.Run`, registro `Logs/misiones-play-final.log`.
- [x] Build jugable de Windows en `Builds/V2-14-Misiones/UltimaCinta.exe`. Unity registró `Build Finished, Result: Success` en `Logs/misiones-build.log`. Para repetirla, ejecutar Unity con `-batchmode -quit -projectPath . -executeMethod UltimaCinta.Editor.UltimaCintaGeneratedMansionRestore.BuildMissions -logFile Logs/misiones-build.log`.
- [x] Cuatro clientes Photon pasaron por las cinco fases y registraron la recuperación de la pieza de cinta. El tercer cliente activó la visión nocturna en la sala favorita y el cuarto se escondió. El desplazamiento se hizo con posicionamiento asistido. Registros en `Logs/cinta-1d03f9db819b/player-0.log` a `player-3.log`. Build de pruebas con `UltimaCinta.Editor.UltimaCintaGeneratedMansionRestore.BuildMissionsQA`, log `Logs/misiones-qa-reinicio.log`. Para repetir, ejecutar `Tools/probar_cinta_cooperativa.ps1 -Player Builds/V2-14-Misiones-QA/UltimaCinta.exe`.
- [ ] Aceptación humana del recorrido, del primer plano, de los escondites y del balance ritual.

**Recorrido manual en Windows**

1. Abrir `Builds/V2-14-Misiones/UltimaCinta.exe`. Para probar en pareja, abrir otra instancia, crear una sala en la primera y unirse desde la segunda. Pulsar J en la camioneta y comprobar que solo aparecen Misiones y Controles.
2. Caminar desde el recibidor hasta el comedor. Seguir las indicaciones hasta que la cámara detecte la sala favorita. Pulsar N allí para ver el rostro y escuchar el alarido. Con sustos reducidos se atenúa el audio y se omite el primer plano.
3. Tras «¡CORRE!», pulsar E frente a un armario o una cama con escondite. Abrir J en ambas instancias y comparar el desbloqueo. Leer una carta en el salón de música, el taller de maniquíes o la biblioteca ampliada y consultar Cartas desde el otro cliente.
4. Completar la investigación y encender las velas del ritual. Comparar las grietas con las del primer encuentro, observar el temblor de los muros y vigilar la cordura dentro de la casa.

**Archivos de esta entrega.** En `Assets/Scripts/Ghost/`, el encuentro y su réplica están en `GhostWorldController.Encounter.cs` y `GhostWorldController.cs`. La lectura de salas usa `GhostIndoorMap.cs` y `FieldRoomGuide.cs`. Diario, fichas, evidencias y cartas usan `GhostJournal.cs`, `GhostType.cs`, `EvidenceTerminal.cs`, `GhostWorldController.Archive.cs` y `GhostWorldController.Echoes.cs`. Terror y ritual usan `GhostWorldController.Scares.cs`, `GhostWorldController.Possession.cs`, `GhostAgent.cs`, `MansionFractures.cs` y `SanityController.cs`. El balance está en `Assets/Scripts/Data/GameConfig.cs`. El flujo local y el refugio usan `UI/TapeObjectives.cs`, `Interaction/ArchiveInscription.cs`, `Interaction/HideoutInteractable.cs` y `Player/NetworkPlayerAvatar.cs`, bajo `Assets/Scripts/`. El arte está en `Assets/Resources/Retratos/` y `Tools/retratos_misiones.py`, con procedencia en `Docs/AssetList.md`. Pruebas y distribución en `Assets/Editor/MissionPlayCheck.cs`, `TapePlayCheck.cs`, `InvestigationPlayCheck.cs`, `UltimaCintaGeneratedMansionRestore.cs` y `Assets/Scripts/UI/TapeCoopProbe.cs`.

### Camioneta y llaves · V2-13

- [x] Velas, incensario y recipientes apoyados y orientados según su forma. Las pastillas tienen su malla a escala reducida y se retiraron las piezas provisionales junto al equipo. Capturas de los estantes en `Logs/cabina-estante--1.png` y `Logs/cabina-estante-1.png`.
- [x] Las llaves se recogen y se registran con su nombre en español. Tras recogerlas desaparece su modelo del mundo y se oculta la representación en primera persona. Se conservan los identificadores que consultan las puertas.
- [x] Build Windows en `Builds/V2-13-Rebobinado/UltimaCinta.exe`. Prueba individual en Play Mode con `UltimaCinta.Editor.VanRepairsCheck.Run`. Registros en `Logs/cabina-build.log` y `Logs/cabina-play.log`.

### Visibilidad y ataque · V2-12

- [x] Espejo de pie de 1,20 m en el recibidor y fotografía del comedor reposicionados delante de sus muros. La comprobación en Play Mode confirmó que ambas zonas de interacción quedan accesibles. Capturas en `Logs/campo-Apparition.png` y `Logs/campo-FreezingTemperature.png`.
- [x] El HUD permanece cuando se agota la batería. En la mansión el desgaste pasa a 0,35 puntos/s con luz y 0,48 a oscuras, antes de sumar la influencia del fantasma. Únicamente consumir una pastilla recupera cordura.
- [x] Las dos manos se ven al recibir el ataque mortal con la batería agotada y se retiran al pasar a espíritu. Captura en `Logs/campo-manos.png`.
- [x] Build Windows en `Builds/V2-12-Rebobinado/UltimaCinta.exe`. Registros de compilación y prueba individual en `Logs/campo-final-build.log` y `Logs/campo-final-play.log`. Métodos `BuildFieldRepairs` y `FieldRepairsCheck.Run`.
- [ ] Repetir el escenario de ataque en cooperativo con la V2-12.

### Rebobinado · V2-11

- [x] Play Mode individual verificó cuatro rastros: medición sin REC, captura con REC, rebobinado en la camioneta, recuperación solo en el escondite, ritual bloqueado con un sospechoso incompatible y extracción voluntaria tras revisar la cinta final. Ver `Logs/rebobinado-play.log` y `Logs/rebobinado-espectro.png`. Las interacciones se invocaron con una prueba automatizada que posiciona al investigador.
- [x] Cuatro piezas originales de Blender y cuatro mallas revisadas. Unity verificó de 1.447 a 1.559 vértices por rig y las poses Vigilar, Cubrir y Sobresalto. Fuente en `ArtSource/Bestiario-Rebobinado.blend`.
- [x] Build Windows en `Builds/V2-11-Rebobinado/UltimaCinta.exe`, generada con Unity 6000.5.6f1 y el método `UltimaCinta.Editor.UltimaCintaGeneratedMansionRestore.BuildRebobinadoDistribution`. Los tres planos del prólogo se mostraron al iniciar el ejecutable. Registros `Logs/rebobinado-build.log` y `Logs/rebobinado-inicio.log`.
- [x] Cuatro clientes gráficos de Photon observaron captura, rebobinado y recuperación. El anfitrión grabó, el segundo investigador rebobinó en el monitor y el tercero recuperó la pieza. Registros en `Logs/cinta-7df844441df6/`. La prueba automatizada usa posiciones controladas con NetworkTransform.
- [x] Prueba gráfica de cacería con cuatro clientes a 640 × 360 y DX11. Movimiento, tres escondites, cadáver visible y recogida de equipo. FPS medios por rol: 98,0 / 116,9 / 111,3 / 130,7. Registros en `Logs/archivo-f8045549c5/`. El recorrido automatizado usa un tramo a pie y posicionamiento asistido para los escondites y el cadáver.
- [ ] Validar con personas la legibilidad de los rastros y los modelos, y medir la duración de la campaña completa.

### Investigación por lugares · V2-10

- [x] Cinco estaciones vinculadas a objetos de la mansión. El EMF se usa en la cuna de U-D5, el termómetro sobre el retrato del comedor y el libro en la máquina de escribir del estudio. El espejo del recibidor y la estantería de la biblioteca se examinan con visión nocturna. E o Q solicitan una lectura. El diario muestra pendientes, positivas y negativas, filtra los cuatro perfiles y separa consultar el expediente de señalar un sospechoso.
- [x] Cada perfil tiene un rastro escrito y un sonido propios en una de las estaciones. En Play Mode se comprobaron veinte combinaciones, los rechazos sin medidor o sin visión nocturna y la identificación de los cuatro entes. Se verificó que existe el audio de cada rastro. Registro en `Logs/investigacion-play.log`. Método `UltimaCinta.Editor.InvestigationPlayCheck.Run`.
- [x] Se mantuvieron 12 baterías y 8 pastillas en total. La mitad sigue en la camioneta y el resto se reparte entre dos cajoneras de la casa.
- [x] Compilación Windows con Unity 6000.5.6f1, método `UltimaCinta.Editor.UltimaCintaGeneratedMansionRestore.BuildInvestigation`. Ejecutable en `Builds/V2-10-Investigacion/UltimaCinta.exe` y registro en `Logs/investigacion-build.log`.
- [x] El ejecutable dibujó los tres planos del prólogo al arrancar. Registro en `Logs/investigacion-inicio-visible.log`.
- [ ] Recorrido humano y validación de las lecturas compartidas con cuatro clientes gráficos en esta build. La prueba de Play Mode invoca las interacciones directamente.

### Posesión · 1 de diciembre

- [x] Build Windows V2-09-Posesion y build de desarrollo generadas con Unity 6000.5.6f1. Registro en `Logs/posesion-publicable.log`.
- [x] Los cuatro investigadores llevan cámara personal. Sus modelos usan los mapas originales de color, relieve y material y seis animaciones por rig. Render del prefab en `Docs/Investigadores-V209.png`. Cinco ofrendas recuperan sus texturas y siluetas originales con copias optimizadas en Blender.
- [x] Perímetro de 114,8 × 46 m. Las 41 puertas pasaron en ambos sentidos y el NavMesh encontró camino a las 18 salas de las alas.
- [x] Sala Photon con dos clientes. La prueba seleccionó la variante de posesión, el enemigo atacó dentro de la casa y ambos clientes observaron la muerte y el fin de la partida sin generar IA. Registros en `Logs/taller-a1aedea8`.
- [x] En la variante de IA, cuatro clientes gráficos D3D11 a 960 × 540 en una RTX 2050. Tres investigadores se escondieron en cacería y vieron el cadáver. Uno recuperó el equipo. FPS medios por rol 0–3 de 96,7 / 121,8 / 116,7 / 149,7. Registros y capturas en `Logs/archivo-949a665653`.
- [x] En individual se verificaron telegráfo y retorno, radio, sellos, visión nocturna, guardado parcial y muerte única con transición a espíritu. Registro en `Logs/posesion-solo-final.log`.
- [ ] Aceptación visual y de balance en una sesión humana. Revisar especialmente las manos al filmar y si el poseído resulta justo para dos jugadores.
  
Para reproducir: `UltimaCinta.Editor.UltimaCintaGeneratedMansionRestore.BuildPossession`, `Tools/test_taller_puzle.ps1 -Players 2 -Build V2-09-Posesion-QA -Possession` y `Tools/test_graphics_hunt.ps1 -Build V2-09-Posesion-QA`. Para jugar, abrir `Builds/V2-09-Posesion/UltimaCinta.exe`. J abre el diario, Controles muestra las teclas, y leer el primer testimonio dispara el interludio del armonio con efectos normales.

### Ecos con voz · 30 de noviembre

- [x] Unity 6000.5.6f1 generó `Builds/V2-08-Ecos-Voz/UltimaCinta.exe` y la edición QA. La auditoría cruzó 41 puertas en ambos sentidos, con una cápsula de 1,80 × 0,60 m. Se reubicaron cajas y generador y se corrigió el descanso inferior de la escalera exterior. Registro en `Logs/voz-entrega.log`.
- [x] Cuatro figuras originales con 14 animaciones cada una. Doce fragmentos narrativos, tres por figura. Sollozos, susurros, voces, gritos e impactos por perfil. Nuevo telégrafo de Blender de 324 triángulos.
- [x] Telégrafo y retorno, sintonía, sellos, reanudación de metraje parcial y muerte en solitario. Registro en `Logs/voz-individual.log`.
- [x] Dos y cuatro clientes Photon completaron ambos relevos y los sellos. Cada cliente recibió una trama de voz de otro. Se inyectaron muestras de prueba en el transporte, sin usar un micrófono. Registros en `Logs/taller-f2f0ebb2` y `Logs/taller-2e61df34`.
- [x] Cuatro clientes gráficos en una RTX 2050 a 960 × 540 con D3D11. Tres investigadores se escondieron durante una cacería y vieron el cadáver. Uno recuperó el equipo. FPS medios por rol 0–3: 59,2 / 123,4 / 72,1 / 169,6. La prueba automatiza el desplazamiento y coloca los avatares en puntos de control. Capturas y registros en `Logs/archivo-d45a004eba`.
- [ ] Escucha con dos micrófonos físicos y auriculares a distintas distancias. Campaña con personas para evaluar miedo, navegación y variedad durante ocho horas.

**Reproducción.** Métodos de Unity por consola: `UltimaCinta.Editor.UltimaCintaGeneratedMansionRestore.BuildVoice` y `UltimaCinta.Editor.HorrorPlayVerification.Run`. Pruebas de salas con `Tools/test_taller_puzle.ps1 -Players 2 -Build V2-08-Ecos-Voz-QA`, repetir con `-Players 4`. Gráficos con `Tools/test_graphics_hunt.ps1 -Build V2-08-Ecos-Voz-QA`.

### Edición Archivo · 28 de noviembre

**Patio y sonido.** En `Mansion_Generated` se verificó un muro con colisión de 42,8 × 2,7 m en el borde del terreno del lado de la camioneta (z = −16,8 m). El horneado del NavMesh procesó 506 piezas. Se sustituyeron las tres pisadas y el latido por WAV mono pregrabados con licencia CC0, y se retiró el bucle sintético continuo del investigador. El evento de pisadas puede recorrer parte de una habitación con la cadencia de caminar. La comprobación de fase 6 cargó el catálogo de 25 clips y validó 4 fantasmas y 41 puertas. Registro en `Logs/archivo-patio-build.log`. Queda la escucha en una partida por parte del jugador.

Auditoría del diario y del ejecutable. La distribución anterior V2-08 carece de `DrawTasks` y de `ArchiveCinematic`. Ambas funciones están en V2-08-Archivo. Se cambió el fondo del diario por papel opaco y se ajustó su escala para que las seis pestañas y los objetivos quepan en ventanas bajas. Al abrirlo se selecciona Tareas. Falta la aceptación visual del jugador.

En `Logs/archivo-06ac16e86b`, cuatro procesos Direct3D 11 a 960 × 540 recorrieron entre 7,0 y 7,1 m. Tres se ocultaron durante la cacería y detectaron el cadáver en cámara. El anfitrión recuperó el equipo. Los roles 0–3 registraron 18,1 / 37,3 / 20,4 / 54,5 FPS. La compilación del diario coincidió con parte de la prueba. La muerte fue controlada y el recorrido se limitó a la galería. Los pasos y latidos de producción siguen sintetizados.

La galería oriental añade 182 m², tres sellos y tres testimonios repartidos por la mansión. El diario comparte las tareas del equipo. Ocho capítulos guardan el avance y cambian las condiciones del ritual. Se sustituyeron las mallas antiguas por cuatro monstruos gratuitos CC0, con once animaciones por figura. Las fuentes y los sonidos figuran en `Assets/StreamingAssets/CREDITOS-ARCHIVO.txt`.

La prueba en Play Mode comprobó los cambios de visibilidad al alternar la visión nocturna y la resolución del archivo (`Logs/archive-play.log`). La duración de la campaña y el balance con personas siguen pendientes de medición.

Prueba Photon en la edición Archivo: las cuatro copias completaron ofrendas, velas y tres oleadas y recibieron victoria (`Logs/v208-e0d3287e4848`). Al cerrar el proceso del creador en otra cacería, los tres invitados terminaron el ritual del Vampiro y recibieron el mismo final (`Logs/v208-683d670688a6`). Se corrigió la creación del equipo caído al morir un invitado. Los cuatro clientes Direct3D 11 recorrieron la galería, tres entraron y salieron de escondites y el anfitrión recuperó la ofrenda de la víctima, que pasó a espíritu (`Logs/archivo-9bfb9c928e`).

### V2-01 — Multijugador y controles (crítica)

Corrección de cierre de partida: el ritual deja de consultar a Fusion al invalidarse el estado del fantasma. Unity 6000.5.6f1 recompiló el proyecto. Una prueba en el Editor verificó el estado local, el búfer de red inválido y la retirada del objeto. Queda repetir la salida de una partida online desde Play Mode.

La prueba automatizada con cuatro procesos confirmó movimiento, réplica y recorrido completo de la rampa. Queda la revisión manual y la matriz de interacciones y traspaso de IA activa. Ver `Docs/QA_V2_01.md`.

- [x] Verificar versión real de Unity, rama, estado Git y escenas/prefabs activos (Unity 6000.5.6f1, rama `main`, árbol con cambios sin confirmar; Bootstrap, Lobby y Mansion_Generated incluidos en QA4; prefab de jugador y objeto soltado instanciados en QA3). Evidencia: `Docs/QA_V2_01.md`.
- [x] Reproducir el fallo de movimiento online: captura original junto a la pared y repetición automatizada con entrada activa y posición fija en un punto despejado de la cabina. Ver `Docs/QA_V2_01.md`.
- [ ] Corregir Input System, foco/cursor, autoridad local y simulación del avatar.
- [ ] Corregir caminar, mirar, correr, agacharse e interactuar en modo online.
- [ ] Asegurar cámara, UI y AudioListener locales; réplicas sin input.
- [ ] Configurar lobby para 1–4 jugadores, rechazo del quinto e inicio explícito.
- [x] Crear cuatro spawns independientes, seguros y reservados. Los cuatro clientes registraron las mismas cuatro posiciones distintas de la cabina.
- [ ] Garantizar un avatar por jugador, sin duplicados ni regeneración involuntaria.
- [x] Permitir salida y entrada por la rampa. Cuatro procesos completaron el recorrido en paralelo con entrada sintética. La aceptación con personas queda pendiente.
- [ ] Sincronizar posición, rotación, postura, linterna, camcorder e inventario.
- [ ] Sincronizar puertas, luces, generador, recogida/suelta y diario.
- [ ] Resolver desconexiones, reconexión si procede y liberación de plazas.
- [ ] Transferir autoridad del mundo, IA y reloj al salir el creador.
- [ ] Probar 1, 2, 3 y 4 clientes y quinto rechazado; registrar logs.
- [ ] Probar con al menos dos PCs y validar manualmente movimiento e interacciones.
- [ ] Compilar, documentar cambios y obtener aceptación de fase.

### V2-02 — Camioneta y equipamiento (alta)

Ajuste de ritmo y final de partida: Llegada dura 300 segundos en el perfil normal. El ritual se activa con tres ofrendas, tres velas y una elección en el diario. El fantasma aparece cerca del círculo y conserva las reglas de visibilidad de la camcorder. La noche conserva su duración nominal de 180 minutos. La prueba en el Editor verificó la transición a los 300 segundos y una invocación durante Llegada, con tres oleadas y victoria. Registro en `Logs/v2-02-ritual-build.log`.

Corrección tras la prueba de juego: la llave del sótano queda en una cajonera a 2,17 m del disparador de la cama. La prueba de raycast alcanzó la llave. Al esconderse, el jugador permanece anclado hasta pulsar E otra vez después de soltarla y la salida se valida antes de moverlo. El acto Llegada protege de ataques letales. Después, una cacería tiene aviso y el ataque exige cercanía sostenida y línea despejada. Al morir, la cámara cae, se oye un impacto y un latido y la pantalla funde antes del modo espectador. Unity verificó la protección durante Llegada y que una pared bloquea el ataque. La build de prueba es V2-02-Escondites. La prueba visual de la secuencia durante una partida queda pendiente.

Ajuste solicitado tras la primera entrega: llaves sobre las cajoneras de la mansión, pastillas en el estante central y diario en la mesa de operaciones. El diario conserva el historial personal y tacha los objetos que ya se recogieron. Unity verificó las dos llaves sobre las cajoneras y compiló V2-02-Llaves-Diario con 0 errores. La prueba de lógica comprobó que la llave es obligatoria y que el historial conserva la marca tras usar o retirar un objeto. Registros en `Logs/v2-02-llaves-build.log` y `Logs/v2-02-diario-logic.log`.

La primera build Windows V2-02-Camioneta quedó lista para QA. Unity 6000.5.6f1 compiló con 0 errores y 54 advertencias. Se verificaron 22 grupos de suministros, su ubicación en la camioneta y todas las ofrendas de los cuatro tipos. Una prueba en el Editor comprobó agotamiento de existencias, reposición desde la base, camcorder única por jugador y reemplazo de cinta.

Evidencia en `Logs/v2-02-build-command.log`, `Logs/v2-02-stock-logic.log` y `Logs/v2-02-player-smoke.log`. Cuatro procesos de la build se conectaron a la misma sala y cargaron la mansión. Los registros están en `Builds/V2-02-Camioneta/logs/uc-v202-team-210217-*.log`. La aceptación requiere equiparse simultáneamente en una partida y comprobar la rampa, la competencia por el fusible y la seguridad de la base durante una cacería.


- [ ] Rediseñar cabina interior/exterior con modelo, materiales y escala coherentes.
- [ ] Añadir paneles, piso, techo, puerta, rampa, estanterías, mesa, cables y cajas.
- [ ] Añadir iluminación cálida, señalización y monitores.
- [ ] Garantizar pasillo despejado, cuatro spawns y acceso sin colisiones bloqueantes.
- [x] Reubicar todas las herramientas iniciales en la camioneta.
- [x] Reubicar baterías, cintas, pastillas, sal y objetos rituales en la camioneta. Las dos llaves quedan en la casa.
- [ ] Eliminar generación inicial de suministros dentro de la casa, incluso al regenerar escena.
- [ ] Adaptar progresión y desbloqueos a objetivos/actos sin suministros escondidos.
- [ ] Configurar cantidades y stock compartido; recoger, soltar y reponer.
- [ ] Verificar inventario de tres ranuras más camcorder y evitar duplicación.
- [ ] Mostrar mapa de plantas, estado de jugadores, cordura y monitor de cámara.
- [ ] Mantener grabación/reproducción local y documentar alcance real del monitor.
- [ ] Proteger base y exterior de enemigos y sustos hostiles.
- [ ] Probar cuatro jugadores equipándose simultáneamente, competencia por stock y cero suministros iniciales dentro.
- [ ] Compilar, documentar cambios y obtener aceptación de fase.

### V2-03 — Mansión y ambientación (alta)

La build de prueba V2-03 aplica acabados a los 31 recintos de `Mansion_Generated`. Incluye cuatro acabados de suelo, frisos de tres colores, conductos, luz azul grisácea y ventanas tapiadas y macetas en el porche. Las piezas visuales interiores carecen de colisión. Se conservaron la distribución del plano, los muebles, las llaves y los escondites de la escena.

Se corrigió la capa compartida por suelos y fantasmas que hacía desaparecer la geometría al apagar la camcorder. El horneado de NavMesh usa ahora la capa `MansionNavigation`, incluye paredes y marcos y conecta con las rampas ajustadas a ambas cotas del plano. La prueba en Unity 6000.5.6f1 encontró suelo en 31/31 recintos, 13/13 muestras de apoyo en cada escalera interior, 9/9 en P-B7 y rutas completas del NavMesh en S1–S4 y dos puertas de planta baja. El validador del plano devolvió OK. Ver `Logs/v2-03-final-qa.txt` y `Docs/PruebaMultijugador.md`.

Build Windows `../Builds/V2-03-Mansion/UltimaCinta.exe`, 0 errores y 54 advertencias. Registro en `Logs/v2-03-build.log`. Dos clientes cargaron la mansión en la misma sala y registraron el mismo fantasma en `Logs/v2-03-host.log` y `Logs/v2-03-guest.log`. Capturas de Unity de las cuatro plantas y el acceso en `Logs/v2-03/final/`. Pendientes la revisión del mobiliario particular por recinto, el pulido exterior y la prueba manual del recorrido y los escondites con cuatro personas.

- [x] Auditar el plano de 31 recintos, su conectividad y la geometría de las escaleras.
- [ ] Mejorar distribución y densidad antes de ampliar superficie.
- [ ] Crear rutas alternativas, bucles de persecución, zonas de cruce y escondites.
- [ ] Corregir colisiones, paredes, techos, suelos, puertas, ventanas y escaleras.
- [ ] Decorar sala, recibidor, comedor y cocina de forma diferenciada.
- [ ] Decorar sala TV, despensa, estudio, biblioteca y baño de visitas.
- [ ] Decorar garaje, ampliación y pasillos de servicio.
- [ ] Decorar dormitorios principales, secundarios e infantil.
- [ ] Decorar baños superiores, costura, galería, pasillos y vestíbulo de escalera.
- [ ] Decorar caldera, bodega, generador, sala ritual, sótano y desván.
- [ ] Añadir muebles, fotografías, cortinas, juguetes, vajilla, libros, cajas y tuberías.
- [ ] Generar modelos propios faltantes, con pivotes, escala, materiales y colisiones adecuados.
- [ ] Aplicar desgaste, humedad, polvo, manchas, grietas y materiales realistas.
- [ ] Mejorar fachada, terreno, vegetación, niebla, porches y accesos.
- [x] Mejorar iluminación individual por habitación y conservar visibilidad útil.
- [x] Actualizar generadores y documentar la geometría de escaleras.
- [x] Actualizar la escena de producción y hornear NavMesh interior, incluyendo escaleras.
- [ ] Recorrer todos los niveles, comprobar P-B7, rutas y escondites con cuatro personas.
- [ ] Compilar, documentar capturas/resultados y obtener aceptación de fase.

### V2-04 — Enemigos, animación e IA (crítica)

El modelo del Ghoul reducía su altura mediante escala durante toda la partida. Los cuatro enemigos reutilizan sus mallas propias con rig, skinning y clips. El Ghoul usa una pose baja articulada en patrulla y un clip de levantamiento al comenzar la cacería. La animación de ataque sigue el progreso de contacto que replica la autoridad, y los cuatro avatares remotos reproducen la locomoción a partir de su estado de red. Los clips mantienen el apoyo al suelo y el NavMesh dirige el desplazamiento.

La IA considera visión y ruido, busca la última posición conocida y descarta investigadores muertos, escondidos o fuera de la mansión. Las rutas de NavMesh se aceptan solo si son completas y permanecen dentro de la geometría interior. El Espectro atraviesa paredes dentro de una planta y valida el punto de salida.

La prueba en Unity 6000.5.6f1 verificó 4 prefabs con 44 clips de enemigo, 24 comprobaciones de pose, cuatro avatares con 16 clips, 80 sorteos, cuatro casos forzados y los límites interiores. Build de desarrollo `../Builds/V2-04/UltimaCinta.exe`, 0 errores y 54 advertencias. Ver `Logs/v2-04-release.log`, `Logs/v2-04-capturas/` y `Docs/PruebaMultijugador.md`.

La build final inició los cuatro tipos en cuatro salas controladas. Cada creador registró un solo sorteo. El invitado no volvió a sortear y recibió el mismo Ghoul, sala y agresividad. El Espectro y el Poltergeist registraron rutas interiores completas. Queda la prueba de cacería, pérdida de objetivo, ataque y migración de autoridad con personas, además del balance y la revisión visual del Ghoul en movimiento. Evidencia en `Logs/v2-04-release-*.log`.

- [x] Auditar por qué el mismo enemigo parece aparecer agachado en modo solo.
- [x] Limitar la selección forzada a QA de editor o build de desarrollo con indicadores explícitos.
- [x] Sortear una entidad, sala y agresividad por sesión con autoridad única.
- [x] Probar varias semillas y el inicio de los cuatro tipos en local y online.
- [ ] Revisar y mejorar modelos Ghoul, Vampiro, Poltergeist y Espectro.
- [x] Crear rig, skinning y animaciones para los cuatro enemigos.
- [x] Crear clips de reposo, acecho, caminar, correr, girar, buscar, atacar y recuperación.
- [x] Animar al Ghoul con poses articuladas de arrastre y levantamiento.
- [x] Crear clips de reposo, marcha, carrera y marcha agachada para los avatares remotos.
- [ ] Integrar Animator y sincronizar sus estados sin conflicto con navegación.
- [ ] Ajustar pivotes, pies, altura, colliders, NavMeshAgent y escaleras.
- [ ] Implementar detección por visión, ruido y comportamiento del tipo.
- [ ] Implementar persecución, pérdida de objetivo y búsqueda de última posición.
- [ ] Implementar ataque efectivo y validación de alcance/obstáculos.
- [ ] Balancear velocidades, aceleración y stamina en GameConfig.
- [ ] Diferenciar capacidades de los cuatro enemigos sin alterar sus evidencias.
- [ ] Confinar enemigos a la casa con navegación y límites explícitos.
- [ ] Impedir atravesar suelos/paredes por error; habilidad interior deliberada del Espectro.
- [ ] Excluir exterior, camioneta, cadáveres y espíritus como objetivos.
- [ ] Probar los cuatro enemigos, rutas, cacería, ataques y límites en red.
- [ ] Compilar, documentar resultados y obtener aceptación de fase.

**QA del relevo durante cacería.** En la ejecución `Logs/v208-8ce474914115` se cerró el proceso del creador con el Espectro en cacería ritual. El cliente 1 registró autoridad de IA, estado de fantasma y reloj. Los clientes 1, 2 y 3 registraron victoria en la tercera oleada. La persecución y los escondites con cuatro personas quedan pendientes.

### V2-05 — Terror dinámico y objetos físicos (crítica)

El director usa la autoridad del mundo de Fusion y conserva el temporizador, el evento activo y la máscara de platos rotos durante el relevo de autoridad. Usa los marcadores interiores de la mansión y los datos de cordura, distancia a compañeros, acto y actividad de la IA. Las apariciones, pasos falsos, apagones, portazos, loza, libros y televisores se presentan desde el mismo estado. Los efectos suaves se eligen en Ajustes. En `Logs/v208-horror-play.log`, Play Mode verificó la exclusión de la camioneta, seis platos colocados, el movimiento de un plato, cuatro fragmentos al romperse y una aparición forzada. Queda comparar la presentación de cada evento entre cuatro pantallas.

- [x] Crear director de terror autoritativo y configurable. Compilación con el tejedor de Fusion, selección en autoridad y prueba de presentación en Play Mode.
- [ ] Variar intensidad por fase, cordura, soledad y actividad de fantasma.
- [ ] Implementar cooldowns, presupuesto de eventos y prevención de repetición.
- [ ] Implementar apariciones en puertas, pasillos, espejos y cortinas.
- [ ] Implementar sombras, siluetas y apariciones falsas de cordura.
- [ ] Añadir respiraciones, susurros, risas, golpes y pasos falsos.
- [ ] Añadir puertas que se abren/cierran solas y luces que parpadean.
- [ ] Añadir apagones, TV con estática y actividad eléctrica.
- [ ] Añadir sillas arrastradas, cuadros caídos, libros lanzados y muñecos desplazados.
- [ ] Añadir platos y vasos rompibles, con física y estados intacto/roto.
- [ ] Sincronizar eventos físicos y persistencia de objetos rotos sin duplicación.
- [ ] Implementar screamers no letales con modelo, sonido y distorsión.
- [ ] Crear variaciones por tipo, sala y contexto.
- [ ] Separar eventos individuales de eventos compartidos; no generar evidencia falsa.
- [ ] Prohibir eventos hostiles en base segura y evitar bloqueo de rutas esenciales.
- [ ] Añadir ajustes de intensidad de destellos, sobresaltos y movimiento de cámara.
- [ ] Probar eventos forzados de QA y variedad real en partidas normales de cuatro clientes.
- [ ] Compilar, documentar cambios y obtener aceptación de fase.

### V2-06 — Cacería, posesión, muerte y modo fantasma (crítica)

La secuencia local de muerte incorpora manos animadas. El avatar remoto muestra el cadáver, el audio es espacial y el espíritu conserva una cámara móvil con visión de la entidad. Al morir se intentan soltar las ranuras del inventario una vez y se desactivan movimiento, herramientas, interacción y diario. La velocidad de cacería tiene un factor configurable según el tamaño del equipo. Play Mode verificó que dos solicitudes de muerte generan una sola secuencia, que el control vivo se desactiva y que el controlador espiritual se activa. Falta comprobar en red la pose y recuperación de los objetos de la víctima.

- [ ] Añadir señales de inicio de cacería y progresión de intensidad.
- [ ] Bloquear salidas durante cacería cuando sea seguro y desbloquear al terminar.
- [ ] Coordinar persecución, escondites, alcance, animación y ataque letal.
- [ ] Implementar estados vivo, muriendo y espíritu con transición autoritativa única.
- [ ] Crear manos sobrenaturales 3D con rig, material y animación.
- [ ] Mostrar manos acercándose a la cámara y cubriendo los ojos de la víctima.
- [ ] Añadir interferencia, latidos, rostro/screamer, sonido y fundido a negro.
- [ ] Bloquear input del vivo local sin afectar a otros clientes.
- [ ] Mostrar ataque y cadáver a supervivientes, con audio espacial.
- [ ] Soltar equipamiento una vez en posiciones seguras recuperables.
- [ ] Impedir respawn de vivos y duplicación de avatares tras muerte.
- [ ] Implementar espíritu controlable: movimiento, mirada y visión de supervivientes.
- [ ] Permitir atravesar paredes interiores manteniendo suelo y límites.
- [ ] Permitir ver entidad y cadáver; seguimiento opcional de supervivientes.
- [ ] Limitar interacciones espirituales a decoración/luces no esenciales.
- [ ] Impedir que muertos usen herramientas, registren evidencias o completen ritual.
- [ ] Gestionar derrota por muerte total y migración de autoridad durante muerte.
- [ ] Probar muerte en solo, host, invitados, dos muertes próximas y todos muertos.
- [ ] Compilar, documentar cambios y obtener aceptación de fase.

### V2-07 — Audio, visuales, rendimiento y balance (alta)

Se añadió un sonido sintetizado de loza, control de efectos suaves, iluminación de televisor y factores de cacería para equipos pequeños. La linterna respeta los valores del perfil. La prueba de migración tomó muestras de CPU y memoria en `Logs/v208-8ce474914115/process-metrics.csv`. Los máximos de memoria residente observados fueron 154–194 MiB por proceso en modo sin gráficos. FPS, GPU y percepción de dificultad requieren prueba con renderizado.

- [ ] Mejorar pasos según materiales, crujidos, golpes, respiración y susurros.
- [ ] Mejorar sonidos de puertas, objetos rotos, gritos y latidos.
- [ ] Crear sonidos distintivos de cada enemigo, ataque y fase de cacería.
- [ ] Implementar audio espacial, distancia, reverberación y oclusión apropiada.
- [ ] Revisar mezcla, volumen, subtítulos y licencias de audio.
- [ ] Mejorar sombras, reflejos, luces, niebla y visión nocturna.
- [ ] Mejorar interferencia, REC, zoom, cinta, batería y grabación.
- [ ] Revisar HUD, inventario, diario, mapa y tutorial de camioneta.
- [ ] Implementar opciones de accesibilidad de efectos y audio.
- [ ] Optimizar meshes, texturas, LOD, pooling, luces y tráfico de red.
- [ ] Medir FPS, CPU, GPU, memoria y latencia con cuatro clientes.
- [ ] Balancear actividad, sustos, persecución y recursos para 1–4 jugadores.
- [ ] Preservar noche de 180 min nominal y ofrecer perfil de prueba/demo configurable si procede.
- [ ] Realizar pruebas humanas de miedo, variedad, claridad y dificultad; ajustar.
- [ ] Compilar, documentar métricas y obtener aceptación de fase.

### V2-08 — Integración y entrega final (obligatoria)

**Resultados de integración.** Unity 6000.5.6f1 construyó dos players Windows de tres escenas. En `Logs/v208-verified.log` constan ocho casos correctos de ritual, 26 clips originales, cuatro fantasmas y 41 puertas. En `Logs/v208-b01a395b2034` los cuatro procesos cargaron el Espectro. Tres obtuvieron sal, amuleto y vela blanca respectivamente, y los cuatro registraron tres ofrendas, tres velas, tercera oleada y victoria. Distribución en `Builds/UltimaCinta-V2-08-Windows.zip`. Prueba humana en `Docs/QA_V2_08.md`.

La candidata Windows incluye Bootstrap, Lobby y Mansion_Generated. La variante de desarrollo permite repetir el ritual con cuatro procesos usando `Tools/test_cooperative_ritual.ps1` y con `-HostDeparture` para desconectar al creador al detectar una cacería. La sonda acciona los componentes de stock, diario y círculo por código. El recorrido, el ritmo nominal y la aceptación requieren una partida con personas.

- [ ] Verificar cinco evidencias y cuatro combinaciones de identificación.
- [ ] Verificar diario compartido, progresión y ritual de tres oleadas.
- [ ] Probar victoria y fallo de ritual para los cuatro tipos.
- [ ] Probar amanecer y derrota por muerte total.
- [ ] Probar matriz 1/2/3/4 clientes, quinto rechazado y desconexión del creador.
- [ ] Probar sincronización de herramientas, puertas, luces, física, ataques y muerte.
- [ ] Probar todos los recintos, escaleras, escondites y zonas seguras.
- [ ] Realizar varias partidas normales para validar aleatoriedad y variedad.
- [ ] Completar al menos una sesión real de cuatro personas de principio a fin.
- [ ] Completar las cinco partidas de balance pendientes del plan original.
- [ ] Verificar escenas, prefabs, referencias y ausencia de errores bloqueantes.
- [ ] Compilar y generar build Windows V2 versionada.
- [ ] Actualizar GDD/adenda, README, plano, arte, inventario de assets, audio y QA.
- [ ] Entregar logs, rutas, pruebas, instrucciones y lista de errores conocidos.
- [ ] Confirmar aceptación final del usuario; commit/push según AGENTS.md.

## Definición de terminado V2

- [ ] Cuatro jugadores reales pueden entrar, moverse, equiparse e investigar simultáneamente.
- [ ] Modo individual jugable y selección aleatoria de los cuatro enemigos.
- [ ] Camioneta detallada, transitable, segura y con todos los suministros iniciales.
- [ ] Mansión ambientada, navegable y sin errores de colisión.
- [ ] Enemigos animados, peligrosos, con ataque efectivo y límites de casa respetados.
- [ ] Sustos variados, eventos físicos y screamers funcionales.
- [ ] Muerte con manos animadas y modo espíritu controlable sin respawn vivo.
- [ ] Camcorder, diario, evidencias, cordura, reloj y ritual completos.
- [ ] Rendimiento y sincronización aceptables según hardware y pruebas registradas.
- [ ] Prueba humana confirma que hay tensión, miedo y posibilidades justas de supervivencia.
- [ ] Build final verificable, sin regresiones bloqueantes y con documentación actualizada.

---

# Historial V1 — checklist original conservada

# PROGRESS — Última Cinta

Checklist transcrita de `Docs/Última Cinta — GDD y checklist de desarrollo.docx`. Se marcan tareas solo después de terminarlas y probarlas.

## Fase 0 — Preparación (días 1–2)

- [x] Crear PROGRESS.md en la raíz del proyecto con toda esta checklist, y marcar - [x] cada tarea al terminarla.
- [x] Crear proyecto Unity 6 con URP y Input System.
- [x] Instalar Photon Fusion 2, crear una app en el panel de Photon y activar el plan gratis (20 jugadores para desarrollo, 100 para publicar).
- [x] Estructura de carpetas: Scripts/Player, Scripts/Ghost, Scripts/Network, Scripts/UI, Scripts/Data, Prefabs, Scenes.
- [x] Crear GameConfig (ScriptableObject) con: duración real de la noche, velocidad del reloj, batería, cinta, cordura.
- [x] Escena Bootstrap → Lobby → Mansion.
  - Las tres escenas están creadas y registradas en ese orden. `SampleScene` se conserva y sigue primero en Build Settings.
- [x] Hacer la lista de assets que faltan (objetos, muebles, herramientas, fantasmas) con nombre y prioridad.
- [ ] Generar cada asset con Hunyuan3D en hy.3d.tencent.ai y guardarlo en la carpeta Assets/Generated/.
  - El inventario original ya está en `Assets/Generated/`; en esta tarea se integraron los cuatro FBX de jugadores que entregó el usuario en `Assets/Generated/Jugadores/`. No se generaron modelos nuevos en Hunyuan3D.
- [ ] Revisar los términos de uso de Hunyuan3D para juegos publicados antes de lanzar.
  - Pendiente de revisión.
- [x] Importar cada modelo a Unity, ajustar escala, pivote y colisionadores, y guardarlo como prefab.

## Fase 1 — Jugador y camcorder en solitario (días 3–7)

> Estado: implementados los sistemas y generados Assets/Prefabs/Player/Player.prefab y Assets/Scenes/PhaseOneTest.unity; compilación batch de Unity correcta (código 0). Todas las tareas de Fase 1 están implementadas y verificadas en Play Mode.

- [x] Controlador en primera persona: caminar, correr (con stamina), mirar con ratón.
- [x] Agacharse (tecla C).
- [x] Cámara del jugador con overlay de camcorder: luz REC parpadeante, tiempo, batería, cinta.
- [x] Postprocesado found footage: grano, viñeta, aberración cromática, ruido.
- [x] Visión nocturna (tecla N) con consumo de batería 3×.
- [x] Zoom con la rueda del ratón.
- [x] Batería y cinta que se agotan, con avisos y apagado de la cámara a 0.
- [x] Linterna independiente de la cámara (probada en la mansión).
- [x] Sistema de interacción (tecla E): abrir puertas, recoger objetos, usar interruptores.
- [x] Inventario simple de 3 ranuras más camcorder.
- [x] Capa «Ghost» visible solo para la cámara del jugador (culling mask). Probar con un cubo de prueba.
- [x] Prueba: recorrer una sala de prueba, ver el cubo solo por la cámara, gastar batería y cinta.

## Fase 2 — Mansión (días 6–12)

> Nota: todas las tareas de esta fase fueron probadas por el usuario en Unity.

- [x] Construir la mansión por bloques (modular) con paredes y pisos hechos con formas básicas de Unity (ProBuilder) y todos los objetos generados con Hunyuan3D: sótano, planta baja, primer piso, exterior con la camioneta.
- [x] Iluminación baja (probada en Unity).
- [x] Luces de habitaciones con interruptores (probadas en Unity).
- [x] Generador y caja eléctrica con fusible (probados en Unity).
- [x] Colocación de objetos decorativos con sus modelos.
- [x] Puertas con llave y sistema de llaves que desbloquea áreas (probado: la llave se consume; en la Fase 4 se enlaza con los actos).
- [x] Escondites (armarios y camas) que el jugador puede usar (probados: entrar y salir con E).
- [x] Bake de NavMesh en toda la casa (cobertura confirmada en las plantas y las escaleras).
- [x] Puntos de interés marcados: sala favorita candidata, puntos de objeto de ritual, puntos de evidencia (esferas y etiquetas visibles en Unity).
- [x] Prueba: recorrer toda la casa, que las puertas y llaves funcionen, que el NavMesh cubra todo.

## Fase 3 — Fantasma, evidencias y diario (días 10–17)

> Implementación y configuración completadas en Unity `6000.5.6f1`. La configuración de `Mansion_Generated` terminó en batchmode con código 0: cuatro prefabs/tipos, selección de sala, cámara, 31 puntos de evidencia y tabla A/C/D, B/C/E, B/D/E, A/B/E validados. También se agregó una gracia antes de la primera cacería para evitar la muerte casi inmediata observada al probar Ghoul. Queda pendiente probar en Play Mode los cuatro fantasmas y confirmar sus evidencias; la apertura del Editor desde Unity Hub no funcionó durante esta sesión, así que no se marca la prueba final como hecha.

> Seguimiento: los modelos FBX existentes quedaron conectados a objetos en mano y al soltar; se añadieron pastillas y baterías utilizables (Q), cuatro de cada una repartidas por la casa, aparición del fantasma al entrar en la sala favorita y efectos auditivos/visuales para cordura cero. El Editor compiló los cambios y ejecutó la configuración de objetos. Falta verificar estos comportamientos visual y funcionalmente en Play Mode; la vista del Editor quedó negra durante la prueba.

> La interacción de la camioneta ya usa una cabina física con acceso por rampa y equipo recogible; el diario tiene secciones de Evidencias, Fantasmas, Ritual y Notas. Pendiente de verificar la entrada/salida y navegación de secciones en Play Mode.

- [x] ScriptableObject GhostType con: nombre, evidencias, velocidad, comportamiento, objetos de ritual.
- [x] Crear los 4 fantasmas: Ghoul, Vampiro, Poltergeist, Espectro (prefabs normalizados y movimiento por código donde aplica; no se generaron modelos Hunyuan3D nuevos).
- [x] IA base con estados: Deambular, Actividad, Cacería, Descanso.
- [x] Elegir tipo de fantasma, sala favorita y agresividad al iniciar la partida.
- [x] Comportamientos propios: Ghoul (oído), Vampiro (oscuridad y batería), Poltergeist (objetos), Espectro (paredes y teletransporte).
- [x] Interferencia en la cámara según distancia al fantasma.
- [x] Sistema de cacería: duración configurable en el rango del GDD, luces que se apagan, estática en la cámara, jugador atrapado muere.
- [x] Las 5 evidencias: aparición, EMF, termómetro, libro de escritura, orbes.
- [x] Diario: marcar evidencias, filtrar fantasmas posibles, elegir uno (en local; se comparte en red en la Fase 5).
- [x] Sistema de cordura con alucinaciones.
- [x] Modo espectador al morir, con parpadeo de luces.
- [ ] Prueba: forzar cada tipo de fantasma, confirmar que las evidencias coinciden con la tabla del GDD.

## Fase 4 — Reloj y ritual (días 15–20)

> Implementado y compilado en Unity 6. `Mansion_Generated` quedó configurada con 31 puntos válidos para objetos rituales y `PhaseFourTest` ofrece una noche acelerada de 5 minutos. La partida individual llegó desde el inicio hasta las 06:00 y mostró `DERROTA - AMANECIO`. La prueba automatizada `Tools/UltimaCinta/Verificar rituales de los cuatro fantasmas` recorrió 8 casos con los controladores y objetos reales: victoria y fallo por diario incorrecto para cada fantasma. La interacción manual con el ritual dentro de una sesión completa aún no se ha probado.

- [x] Reloj de la noche (22:00–06:00) configurable desde GameConfig.
- [x] Cambio de actos según la hora, con desbloqueo de áreas.
- [x] Objetos de ritual (3 por tipo de fantasma) colocados al azar en puntos válidos.
- [x] Sala del ritual con el círculo: colocar objetos, encender velas.
- [x] Ritual en 3 oleadas con cacerías cada vez más fuertes.
- [x] Si el diario fue correcto: expulsión y victoria. Si no: el ritual falla y el fantasma se enfurece.
- [x] Pantallas de victoria, derrota por amanecer y derrota por muerte total.
- [x] Prueba: una partida completa solo, de principio a fin, con el reloj acelerado (terminó en derrota por amanecer; ramas de ritual y muerte total pendientes de validación interactiva).

## Fase 5 — Multijugador (días 18–25)

> Build Windows y compilación Unity 6 correctas. Dos instancias en la misma PC se unieron a Photon (`Player:1` y `Player:2`), cargaron la mansión y sincronizaron soltar/mostrar/recoger un objeto. Al cerrar el creador con fantasma activo, el invitado siguió conectado y registró el traspaso de autoridad del reloj, el estado global del fantasma y la IA. La build final no registró excepciones en esta prueba. Pendientes: jugar desde dos PCs y comprobar manualmente movimiento/animación, cámara/linterna, puertas/luces, diario/evidencias y muerte/desconexión.

- [x] Pantalla de lobby: crear sala con un nombre y unirse por nombre de sala.
- [x] Conexión con Photon Fusion 2 en Shared Mode; spawn configurado para hasta 4 jugadores.
- [x] Sincronizar jugadores: posición, estado de movimiento, linterna y estado de cámara.
- [x] La autoridad del creador calcula la IA del fantasma y el reloj; el cálculo se transfiere si se desconecta.
- [x] Sincronizar puertas, luces, objetos recogidos, evidencias y diario.
- [x] Capa fantasma local por jugador según el estado de su cámara.
- [x] Manejo de desconexiones: contar al jugador como muerto y mantener el fantasma activo.
- [x] Cualquiera puede marcar evidencias y elegir sospechoso; el diario refleja el estado compartido.
- [x] Prueba QA: dos instancias en la misma PC, recogida de una llave de red y traspaso de autoridad al salir el creador.
- [ ] Prueba con dos PCs distintas y revisión manual de todas las interacciones sincronizadas.

## Fase 6 — Audio, pulido y balance (días 24–29)

- [x] Audio 3D: pasos, puertas, voz del fantasma, latidos según miedo (sonidos de terceros permitidos; guardar la licencia de cada uno).
  - Catálogo original sintetizado en ejecución; no se importó audio de terceros. Se documenta en `Docs/AudioAssets.md`.
- [x] Sonido distinto por cada fantasma y por cada fase de cacería.
  - QA creó y comprobó 16 clips únicos (cuatro tipos de fantasma × cuatro estados), además de pasos, latidos, puertas y UI. La verificación de setup final contó 26 clips sintetizados.
- [x] Efectos visuales de la cámara según la interferencia.
- [x] Menú principal, pausa y ajustes (volumen, sensibilidad, subtítulos).
- [x] Tutorial corto en la camioneta: cómo usar cámara, diario y herramientas.
- [ ] Pasada de balance: probar 5 partidas completas y ajustar GameConfig hasta que dure 2.5–3.5 h.
- [x] Corregir los errores más graves de la lista de pruebas.
  - La revisión de logs y QA de esta fase no encontró excepciones de ejecución que impidan continuar. Las pruebas interactivas pendientes siguen listadas en las fases 3 y 5.

> QA Unity 6: compilación y comprobación estática correctas; Bootstrap, Player, pausa, tutorial, subtítulos, pantalla final, 41 puertas y los cuatro prefabs de fantasma enlazan sus referencias. El reloj principal queda en 180 minutos (3 h nominales). Los ocho casos de ritual volvieron a pasar: victoria y fallo con diario incorrecto para los cuatro fantasmas. Falta jugar y escuchar en Play Mode, y ejecutar las cinco partidas completas; por eso la pasada de balance permanece abierta.

> Integración final: grabación de camcorder a 2 FPS con presupuesto local configurable; el monitor de la camioneta ofrece cámara en directo y reproducción de capturas de la sesión local. La cabina admite cuatro plazas y mantiene visible el modelo exterior `camioneta.fbx`. Se abrió el suelo exterior para enlazar las escaleras P-B7 del sótano. La prueba de red de dos clientes comprobó la llave, la desconexión del host y el traspaso; la corrección posterior de lectura al despawn volvió a pasar sin excepciones.

> QA visual y funcional en Unity 6 con Direct3D 11 (21/11/2026): E permitió entrar y salir por la puerta trasera de la camioneta; cuatro ocupantes tuvieron posiciones distintas y se rechazó el quinto. Recoger la camcorder activó la grabación, generó fotogramas JPG y el monitor mostró primero la textura en directo y luego una grabación. Se separaron los avisos del diario y la interacción. En P-B7 se corrigió la abertura del suelo hacia el exterior y se desplazó la camioneta para liberar el pozo: cinco raycasts consecutivos golpearon peldaños o rampa sin encontrar suelo encima, y la cabina no invade el paso. Siguen pendientes las pruebas manuales de partida completa y con 3–4 personas reales.

## Fase 7 — Entrega (días 29–30)

- [x] Build para Windows (Unity 6, cinco escenas activas): `Builds/PhaseSix/UltimaCinta.exe`.
- [ ] Prueba final con 3–4 amigos en red real.
- [ ] Lista de errores conocidos y mejoras para la v2.

## Definición de «terminado»

- [ ] Se puede crear una sala, unirse por nombre de sala y jugar de 2 a 4 personas.
- [ ] Una partida completa dura entre 2.5 y 3.5 horas.
- [ ] Los 4 fantasmas se pueden identificar y expulsar correctamente.
- [ ] La camcorder es imprescindible: sin ella no se puede ver al fantasma.
- [ ] No hay errores que impidan terminar una partida.







### Entrega de modelos del bestiario para revisión visual
Cuatro archivos Blender y cuatro FBX verificados en Blender 5.3. Cada personaje incluye tres mallas LOD, dos materiales y 14 clips. Paquete y vistas en Arte/Bestiario. Pendientes de integración en Unity, medición comparativa con cuatro clientes y aceptación visual.

- 03/12/2026. El minimapa pinta de morado la sala anunciada de la señal o de la evidencia, con plano auxiliar cuando cambia la planta. Corredor de servicio verificado en el ala este junto al pasaje norte. Compilación C# de runtime y Editor correcta. Prueba visual en Play pendiente por instancia abierta.

- 03/12/2026. Nota de la galería en Diario > Misiones tras reunir las cartas, al terminar los enlaces cooperativos. Indica qué rueda mover, su posición actual y objetivo, el orden de los sellos de la cinta y el siguiente sello. Compilación C# del juego y Editor verificada; comprobación visual pendiente.
