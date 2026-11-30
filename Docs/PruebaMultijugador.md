# Prueba multijugador Photon

La build de Windows admite estos argumentos opcionales para repetir la prueba local sin pulsar botones:

- `-ucCreateRoom <nombre>`: crea una sala.
- `-ucJoinRoom <nombre>`: se une a esa sala.
- `-ucSpawnGhost`: junto con `-ucCreateRoom`, activa el agente del fantasma al cargar la mansión para probar el traspaso de autoridad.
- `-ucDropTest`: el creador agrega y suelta una llave al aparecer en la mansión.
- `-ucPickTest`: el cliente recoge el objeto de red cuando aparece.

Cada instancia debe usar un archivo de log distinto con `-logFile <ruta>`. En los logs se espera ver `adding player [Player:1]` y `adding player [Player:2]`. Para la prueba de objeto, el log del creador muestra `Creador soltó KEY_BASEMENT`, ambos muestran `Objeto de red visible` y ambos terminan con `Objeto de red marcado como recogido`. Al cerrar el creador, el invitado debe seguir en la escena y registrar `Autoridad ... transferida: activa=True` para el reloj, el estado global del fantasma y, si se usó `-ucSpawnGhost`, el agente de IA.

Al ejecutar con `-ucCreateRoom` o `-ucJoinRoom`, Bootstrap carga el Lobby automáticamente para QA. Sin esos argumentos, el flujo normal inicia en el menú principal.

Para validar entre dos PCs, copiar la carpeta completa de la build, iniciar una como creadora desde el lobby y unirse por el mismo nombre desde la otra PC. Los argumentos automatizados sirven solo para QA; el flujo normal del juego continúa siendo el lobby.

## Validación manual V2-01

1. Ejecutar la misma build en todos los equipos. Una persona crea una sala con nombre único desde el menú online. Las demás se unen al mismo nombre y esperan en la sala.
2. Tras ver a todos en el contador, el creador pulsa **Iniciar partida**. Cada jugador debe aparecer dentro de la camioneta en una posición distinta. **Enter** cierra la guía si aparece.
3. En cada equipo, comprobar WASD, ratón, Shift, C, E, F y el inventario. Moverse de uno en uno primero para comprobar que los demás ven el movimiento, la postura y la linterna correctos.
4. Salir caminando por la puerta trasera y la rampa. Volver a entrar. Repetir con los cuatro a la vez. Las cápsulas deben respetar paredes y muebles y permitir que los compañeros se crucen.
5. Probar con un quinto cliente antes de iniciar y con otro intento al empezar la investigación. Luego cerrar el creador y comprobar que los invitados siguen moviéndose y que el reloj y la partida continúan.
6. Dos investigadores intentan recoger el mismo objeto. Debe llegar a un inventario y desaparecer para ambos. Verificar también puertas, interruptores, generador y diario en cada cliente.


## Validación V2-02

1. Crear una sala e ingresar con cuatro investigadores. Tras iniciar, recoger una camcorder por jugador. Cada armario muestra las unidades disponibles al apuntarlo y el tablero incluye las existencias del equipo.
2. Apuntar al tablero de operaciones y pulsar **E**. **Tab** cambia la planta del plano y **M** cierra el tablero. En el monitor de grabaciones, **E** alterna entre vista y reproducción locales.
3. Gastar algo de batería o cinta. Volver a la camioneta, recoger el consumible, seleccionar su ranura y pulsar **Q**. Comprobar que se consume una unidad y se repone el recurso correspondiente.
4. Pedir a dos jugadores que intenten llevarse el único fusible al mismo tiempo. Una persona debe recibirlo. Llevarlo a la caja de G-SER y comprobar que el generador alimenta los interruptores de la casa.
5. Buscar la llave del primer piso encima de la cajonera del estudio y la del sótano encima de la cajonera del dormitorio principal. Comprobar que el reloj no abre los accesos por sí solo. Abrir el diario en la mesa de operaciones con **E** o desde cualquier sitio con **J**. Recoger un objeto y comprobar que aparece tachado en **EQUIPO**. Llevar las tres ofrendas al círculo y encender las tres velas. Elegir en el diario el fantasma identificado. Con el círculo preparado y la elección hecha, comienza la invocación en el sótano. Visitar la casa al inicio y comprobar que los suministros del equipo empiezan en la base.
6. Salir y entrar por la rampa con el equipo. Durante una cacería, validar que la entidad no ataca a los investigadores dentro de la camioneta.

Las cantidades se ajustan en el bloque de atmósfera de `GameConfig`. Para aplicarlas a la escena generada, ejecutar **Tools → UltimaCinta → V2 → Configurar camioneta**.
## Recorrido manual V2-03

1. Iniciar una partida de la build V2-03 y salir por la rampa de la camioneta. Llegar al porche y comprobar que se ven suelo, peldaños y descansos con la camcorder apagada.
2. Recorrer recibidor, comedor y cocina. Volver por baño, biblioteca, estudio y sala. Cruzar dos parejas en los puntos de paso y revisar las puertas abiertas en ambas direcciones.
3. Usar S1 y S2 para subir y bajar del primer piso. Verificar S3 al sótano, S4 al desván y la escalera P-B7 a la intemperie con la llave correspondiente.
4. Usar un escondite bajo una cama y otro tipo armario. Comprobar que el jugador puede quedarse dentro, salir por su cuenta y volver al recorrido.

## Validación V2-04

1. Crear una sala con la build V2-04 y entrar desde otra instancia de la misma build. Verificar que la única entidad aparece con la misma silueta en ambas camcorders.
2. Tras Llegada, cortar la línea de visión del fantasma por una esquina. Comprobar que busca la última posición y que deja de seguir a quien sale, se esconde o muere.
3. Probar las escaleras y la puerta exterior. El fantasma normal sigue las rutas interiores. El Espectro puede cruzar un muro interior y aparecer en la misma planta.
4. Observar al compañero al caminar, correr y agacharse. Probar un ataque y verificar que el fantasma debe tener alcance y línea despejada para matar.

En la build de desarrollo, `-ucGhostQA -ucGhostSeed 204 -ucGhostType Ghoul` habilita el sorteo controlado y sus logs. Se puede cambiar `Ghoul` por `Vampiro`, `Poltergeist` o `Espectro`. El creador de la sala decide una sola vez y el invitado recibe el resultado. En una partida normal el tipo se elige al azar.
