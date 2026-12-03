using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;
using UltimaCinta.Interaction;
using UltimaCinta.Player;

namespace UltimaCinta.UI
{
    [DisallowMultipleComponent]
    public sealed class NetworkLobbyController : MonoBehaviour, INetworkRunnerCallbacks
    {
        private const int MaximumPlayers = PlayerSpawnPoint.SlotCount;
        private const float LobbyConnectionTimeoutSeconds = 35f;
        private const float SessionListTimeoutSeconds = 12f;
        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private string mansionScenePath = "Assets/Scenes/Mansion_Generated.unity";
        private string _roomName = "UltimaCinta";
        private string _status = "Crea una sala o únete por nombre.";
        private bool _busy;
        private bool _connected;
        private NetworkRunner _runner;
        private TaskCompletionSource<List<SessionInfo>> _sessionListSource;
        private PlayerSpawnPoint _spawnPoint;
        private bool _localPlayerJoined;
        private bool _localPlayerSpawned;
        private bool _sceneLoaded;
        private bool _testDropAttempted;
        private bool _testPickAttempted;
        private bool _leaving;
        private bool _startingMatch;
        private UnityEngine.ThreadPriority? _previousLoadingPriority;
        private static NetworkLobbyController _activeLobby;

        /// <summary>Último motivo de desconexión; el menú principal lo muestra al volver.</summary>
        public static string LastDisconnectMessage { get; set; }

        private void Start()
        {
            if (HasCommandLineArgument("-ucPickTest"))
                NetworkDroppedItem.NetworkItemSpawned += OnNetworkItemSpawned;
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length - 1; index++)
            {
                var create = string.Equals(arguments[index], "-ucCreateRoom", StringComparison.OrdinalIgnoreCase);
                var join = string.Equals(arguments[index], "-ucJoinRoom", StringComparison.OrdinalIgnoreCase);
                if ((!create && !join) || string.IsNullOrWhiteSpace(arguments[index + 1])) continue;
                _roomName = arguments[index + 1];
                BeginSessionRequest(create);
                return;
            }
        }

        private void OnDestroy()
        {
            RestoreLoadingPriority();
            if (_activeLobby == this) _activeLobby = null;
            NetworkDroppedItem.NetworkItemSpawned -= OnNetworkItemSpawned;
            if (_runner != null) _runner.RemoveCallbacks(this);
        }

        private void Awake()
        {
            if (_activeLobby != null && _activeLobby != this)
            {
                Destroy(gameObject);
                return;
            }
            _activeLobby = this;
            DontDestroyOnLoad(gameObject);
            // Con dos instancias en el mismo PC la que pierde el foco no debe pausarse ni desconectarse.
            Application.runInBackground = true;
        }

        private void Update()
        {
            TrySpawnLocalPlayer();
        }

        private void OnGUI()
        {
            if (SceneManager.GetActiveScene().name != "Lobby") return;
            if (_activeLobby != this) return;
            if (_connected)
            {
                DrawWaitingRoom();
                return;
            }
            GameMenuStyles.DrawBackdrop();
            var scale = GameMenuStyles.Scale;
            var width = Mathf.Min(Screen.width - 36f, 650f * scale);
            var height = Mathf.Min(Screen.height - 24f, 470f * scale);
            var panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GameMenuStyles.DrawPanel(panel);
            GameMenuStyles.DrawSubtitle(new Rect(panel.x + 32f * scale, panel.y + 24f * scale, panel.width - 64f * scale, 28f * scale), "ARCHIVO 01 · EQUIPO DE INVESTIGACIÓN");
            GameMenuStyles.DrawTitle(new Rect(panel.x + 36f * scale, panel.y + 54f * scale, panel.width - 72f * scale, 64f * scale), "SALA ONLINE");
            GameMenuStyles.DrawRule(panel.x + 48f * scale, panel.y + 124f * scale, panel.width - 96f * scale);
            GameMenuStyles.DrawLabel(new Rect(panel.x + 48f * scale, panel.y + 146f * scale, 150f * scale, 36f * scale), "NOMBRE DE SALA");
            GUI.enabled = !_busy && !_connected;
            _roomName = GameMenuStyles.TextField(new Rect(panel.x + 198f * scale, panel.y + 146f * scale, panel.width - 246f * scale, 36f * scale), _roomName, 32);
            var buttonWidth = (panel.width - 108f * scale) * 0.5f;
            if (GameMenuStyles.Button(new Rect(panel.x + 48f * scale, panel.y + 202f * scale, buttonWidth, 46f * scale), "CREAR SALA"))
                BeginSessionRequest(create: true);
            if (GameMenuStyles.Button(new Rect(panel.x + 60f * scale + buttonWidth, panel.y + 202f * scale, buttonWidth, 46f * scale), "UNIRSE"))
                BeginSessionRequest(create: false);
            GUI.enabled = true;
            GameMenuStyles.DrawBody(new Rect(panel.x + 48f * scale, panel.y + 264f * scale, panel.width - 96f * scale, 70f * scale), _status);
            GUI.enabled = !_busy;
            if (GameMenuStyles.Button(new Rect(panel.center.x - 160f * scale, panel.yMax - 94f * scale, 320f * scale, 44f * scale), "VOLVER AL MENÚ", true))
                ReturnToTitle();
            GUI.enabled = true;
            GameMenuStyles.DrawSubtitle(new Rect(panel.x + 36f * scale, panel.yMax - 34f * scale, panel.width - 72f * scale, 24f * scale),
                $"SHARED MODE · HASTA {MaximumPlayers} INVESTIGADORES");
        }

        private static readonly string[] Levels = { "DIFÍCIL", "EXTREMO", "PESADILLA" };

        internal static int RoomLevel(NetworkRunner runner)
        {
            var info = runner.SessionInfo;
            return info != null && info.IsValid && info.Properties.TryGetValue("difficulty", out var value)
                && value.IsInt ? Mathf.Clamp((int)value, 0, Levels.Length - 1) : 0;
        }

        private void DrawWaitingRoom()
        {
            GameMenuStyles.DrawBackdrop();
            var scale = GameMenuStyles.Scale;
            var width = Mathf.Min(Screen.width - 36f, 650f * scale);
            var height = Mathf.Min(Screen.height - 24f, 450f * scale);
            var panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GameMenuStyles.DrawPanel(panel);
            GameMenuStyles.DrawTitle(new Rect(panel.x + 36f * scale, panel.y + 38f * scale, panel.width - 72f * scale, 64f * scale), "EQUIPO REUNIDO");
            var count = 0;
            if (_runner != null)
                foreach (var player in _runner.ActivePlayers) count++;
            GameMenuStyles.DrawBody(new Rect(panel.x + 48f * scale, panel.y + 124f * scale, panel.width - 96f * scale, 76f * scale),
                $"Sala: {_roomName}\nInvestigadores: {count}/{MaximumPlayers}");
            var canStart = _runner != null && _runner.IsRunning && _runner.IsSceneAuthority && !_startingMatch;
            if (count > 1)
            {
                int level = RoomLevel(_runner);
                var area = new Rect(panel.center.x - 160f * scale, panel.y + 207f * scale, 320f * scale, 44f * scale);
                if (canStart)
                {
                    if (GameMenuStyles.Button(area, "DIFICULTAD  ·  " + Levels[level] + "  >"))
                        _runner.SessionInfo.UpdateCustomProperties(new Dictionary<string, SessionProperty>
                            { ["difficulty"] = (level + 1) % Levels.Length });
                }
                else GameMenuStyles.DrawBody(area, "DIFICULTAD  ·  " + Levels[level]);
            }
            if (canStart && GameMenuStyles.Button(new Rect(panel.center.x - 160f * scale, panel.y + 282f * scale, 320f * scale, 46f * scale), "INICIAR PARTIDA"))
                StartMatch();
            if (!canStart)
                GameMenuStyles.DrawBody(new Rect(panel.x + 48f * scale, panel.y + 282f * scale, panel.width - 96f * scale, 50f * scale),
                    _startingMatch ? "Cargando la mansión..." : "Esperando a que el creador inicie la partida.");
            if (GameMenuStyles.Button(new Rect(panel.center.x - 160f * scale, panel.yMax - 70f * scale, 320f * scale, 42f * scale), "SALIR DE LA SALA", true))
                ReturnToTitle();
        }

        private void StartMatch()
        {
            if (_startingMatch || _runner == null || !_runner.IsRunning || !_runner.IsSceneAuthority) return;
            var index = SceneUtility.GetBuildIndexByScenePath(mansionScenePath);
            if (index < 0) { _status = "La mansión no está incluida en Build Settings."; return; }
            _startingMatch = true;
            if (!HasCommandLineArgument("-ucCreateRoom")) _runner.SessionInfo.IsOpen = false;
            _runner.LoadScene(SceneRef.FromIndex(index), LoadSceneMode.Single);
        }

        public async void ReturnToTitle()
        {
            _leaving = true;
            LastDisconnectMessage = null;
            var runner = _runner;
            _runner = null;
            _connected = false;
            _busy = false;
            _localPlayerJoined = false;
            _localPlayerSpawned = false;
            _sceneLoaded = false;
            if (runner != null)
            {
                runner.RemoveCallbacks(this);
                await runner.Shutdown();
                Destroy(runner.gameObject);
            }
            Destroy(gameObject);
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        }

        private void BeginSessionRequest(bool create)
        {
            if (_busy || _connected) return;
            _roomName = _roomName.Trim();
            if (string.IsNullOrWhiteSpace(_roomName))
            {
                _status = "Escribe un nombre de sala.";
                return;
            }
            if (playerPrefab == null)
            {
                _status = "Falta asignar el prefab de jugador de red.";
                return;
            }
            if (PhotonAppSettings.Global == null || string.IsNullOrWhiteSpace(PhotonAppSettings.Global.AppSettings.AppIdFusion))
            {
                _status = "Falta el App ID de Fusion en Tools > Fusion > Fusion Hub.";
                return;
            }
            _busy = true;
            _status = create ? "Buscando el nombre antes de crear la sala..." : "Buscando la sala...";
            _sessionListSource = new TaskCompletionSource<List<SessionInfo>>();
            CreateOrJoinAsync(create);
        }

        private async void CreateOrJoinAsync(bool create)
        {
            var runnerObject = new GameObject("NetworkRunner");
            DontDestroyOnLoad(runnerObject);
            _runner = runnerObject.AddComponent<NetworkRunner>();
            _runner.AddCallbacks(this);
            var sceneManager = runnerObject.AddComponent<NetworkSceneManagerDefault>();
            var objectProvider = runnerObject.AddComponent<NetworkObjectProviderDefault>();

            try
            {
                using var connectionTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(LobbyConnectionTimeoutSeconds));
                var lobbyResult = await _runner.JoinSessionLobby(SessionLobby.Shared, null, null, null, connectionTimeout.Token, true);
                if (!lobbyResult.Ok)
                {
                    await FailAndResetAsync($"No se pudo conectar a Photon: {lobbyResult.ShutdownReason}.");
                    return;
                }
                var completed = await Task.WhenAny(_sessionListSource.Task, Task.Delay(TimeSpan.FromSeconds(SessionListTimeoutSeconds)));
                if (completed != _sessionListSource.Task)
                {
                    await FailAndResetAsync("No llegó la lista de salas de Photon. Revisa la conexión y vuelve a intentar.");
                    return;
                }

                var sessions = _sessionListSource.Task.Result;
                SessionInfo found = null;
                foreach (var session in sessions)
                {
                    if (string.Equals(session.Name, _roomName, StringComparison.OrdinalIgnoreCase))
                    {
                        found = session;
                        break;
                    }
                }

                if (create && found != null)
                {
                    await FailAndResetAsync("Ya existe una sala con ese nombre. Elige otro nombre o únete a ella.");
                    return;
                }
                if (!create && (found == null || !found.IsOpen || found.PlayerCount >= found.MaxPlayers))
                {
                    await FailAndResetAsync(found == null ? "No existe una sala abierta con ese nombre." : "La sala está cerrada o llena.");
                    return;
                }

                var buildIndex = SceneUtility.GetBuildIndexByScenePath(mansionScenePath);
                if (buildIndex < 0)
                {
                    await FailAndResetAsync("Mansion_Generated no está incluida en Build Settings.");
                    return;
                }

                var lobbyIndex = SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Lobby.unity");
                if (lobbyIndex < 0)
                {
                    await FailAndResetAsync("Lobby no está incluida en Build Settings.");
                    return;
                }
                var sceneInfo = new NetworkSceneInfo();
                sceneInfo.AddSceneRef(SceneRef.FromIndex(lobbyIndex));
                _status = create ? "Creando sala..." : "Uniéndose a la sala...";
                var result = await _runner.StartGame(new StartGameArgs
                {
                    GameMode = GameMode.Shared,
                    // Al unirse se usa el nombre exacto de la sala encontrada: la búsqueda ignora
                    // mayúsculas y, con otro nombre, Photon crearía una sala nueva en silencio.
                    SessionName = !create && found != null ? found.Name : _roomName,
                    PlayerCount = MaximumPlayers,
                    SessionProperties = create ? new Dictionary<string, SessionProperty> { ["difficulty"] = 0 } : null,
                    EnableClientSessionCreation = create,
                    Scene = sceneInfo,
                    SceneManager = sceneManager,
                    ObjectProvider = objectProvider
                });
                if (!result.Ok)
                {
                    await FailAndResetAsync($"No se pudo iniciar la sesión: {result.ShutdownReason}");
                    return;
                }

                _connected = true;
                _busy = false;
                _leaving = false;
                LastDisconnectMessage = null;
                _status = $"Conectado a {_roomName}.";
                if (create && HasCommandLineArgument("-ucCreateRoom")) StartMatch();
            }
            catch (OperationCanceledException)
            {
                await FailAndResetAsync("Photon no respondió a tiempo. Vuelve a intentar.");
            }
            catch (Exception exception)
            {
                await FailAndResetAsync($"Error al conectar: {exception.Message}");
            }
        }

        private async Task FailAndResetAsync(string message)
        {
            RestoreLoadingPriority();
            _status = message;
            _busy = false;
            _connected = false;
            _localPlayerJoined = false;
            _localPlayerSpawned = false;
            _sceneLoaded = false;
            if (_runner != null)
            {
                _runner.RemoveCallbacks(this);
                await _runner.Shutdown();
                Destroy(_runner.gameObject);
                _runner = null;
            }
        }

        private void TrySpawnLocalPlayer()
        {
            if (!_sceneLoaded || SceneManager.GetActiveScene().name != "Mansion_Generated" ||
                !_localPlayerJoined || _localPlayerSpawned || _runner == null || !_runner.IsRunning) return;
            var localPlayer = _runner.LocalPlayer;
            if (_runner.GetPlayerObject(localPlayer) != null)
            {
                _localPlayerSpawned = true;
                return;
            }

            if (_spawnPoint == null || !_spawnPoint.TryGetPose(localPlayer, out var spawnPosition, out var spawnRotation))
                return;
            var playerObject = _runner.Spawn(playerPrefab, spawnPosition, spawnRotation, localPlayer);
            if (playerObject == null)
            {
                _status = "Fusion no pudo crear el jugador de red.";
                return;
            }

            _runner.SetPlayerObject(localPlayer, playerObject);
            _localPlayerSpawned = true;
            TryRunNetworkDropTest(playerObject);
            TryRunNetworkPickupTest(FindFirstObjectByType<NetworkDroppedItem>());
        }

        private void TryRunNetworkDropTest(NetworkObject playerObject)
        {
            if (_testDropAttempted || !HasCommandLineArgument("-ucDropTest")) return;
            var inventory = playerObject.GetComponent<PlayerInventory>();
            var catalog = Resources.Load<UltimaCinta.Data.NetworkItemCatalog>("NetworkItemCatalog");
            var item = catalog != null ? catalog.GetItem(0) : null;
            _testDropAttempted = true;
            if (inventory == null || item == null || !inventory.TryAdd(item))
            {
                Debug.LogError("[Fusion QA] No se pudo preparar el objeto de prueba para soltarlo.");
                return;
            }

            var dropped = inventory.DropSelected();
            Debug.Log($"[Fusion QA] Creador soltó {item.DisplayName}: éxito={dropped}.");
        }

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            RefreshNetworkPlayerCount(runner);
            if (player != runner.LocalPlayer) return;
            _localPlayerJoined = true;
            TrySpawnLocalPlayer();
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            var clock = FindAnyObjectByType<UltimaCinta.Data.NightClock>();
            if (clock != null) clock.ReportDisconnectedPlayer(player.PlayerId);
        }
        public void OnInput(NetworkRunner runner, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            // Un cierre que pedimos nosotros (ReturnToTitle / FailAndReset) ya anuló _runner.
            if (runner != _runner || _leaving || !_connected) return;
            var message = shutdownReason == ShutdownReason.PhotonCloudTimeout
                ? "Photon no respondió a tiempo. Vuelve a entrar a la sala."
                : $"Se cerró la sesión de red: {shutdownReason}.";
            LeaveAfterConnectionLoss(message, shutdownRunner: false, diagnostic: shutdownReason.ToString());
        }
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
        {
            if (runner != _runner || _leaving || !_connected) return;
            LeaveAfterConnectionLoss($"Se perdió la conexión con Photon: {reason}.", shutdownRunner: true);
        }

        private void LeaveAfterConnectionLoss(string message, bool shutdownRunner, string diagnostic = null)
        {
            _leaving = true;
            Debug.LogWarning($"[Fusion] {message} {diagnostic}");
            LastDisconnectMessage = message;
            var runner = _runner;
            _runner = null;
            _connected = false;
            _busy = false;
            _localPlayerJoined = false;
            _localPlayerSpawned = false;
            _sceneLoaded = false;
            if (runner != null)
            {
                runner.RemoveCallbacks(this);
                if (shutdownRunner) _ = runner.Shutdown();
                Destroy(runner.gameObject);
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Destroy(gameObject);
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
        {
            _sessionListSource?.TrySetResult(sessionList);
        }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        public void OnSceneLoadDone(NetworkRunner runner)
        {
            RestoreLoadingPriority();
            _sceneLoaded = SceneManager.GetActiveScene().name == "Mansion_Generated";
            _spawnPoint = _sceneLoaded ? FindAnyObjectByType<PlayerSpawnPoint>(FindObjectsInactive.Include) : null;
            if (_sceneLoaded && runner.IsSceneAuthority)
            {
                // El jugador colocado en la escena se usa solo en individual. En Shared
                // Mode tendría autoridad del master y duplicaría su avatar dinámico.
                foreach (var avatar in FindObjectsByType<NetworkPlayerAvatar>())
                    if (avatar != null && avatar.IsNetworkStarted && avatar.Object.NetworkTypeId.IsSceneObject)
                        runner.Despawn(avatar.Object);
            }
            // El campo de texto del lobby no debe conservar el foco de teclado dentro de la partida.
            GUI.FocusControl(null);
            GUIUtility.keyboardControl = 0;
            RefreshNetworkPlayerCount(runner);
            TrySpawnLocalPlayer();
            if (!_sceneLoaded && HasCommandLineArgument("-ucCreateRoom")) StartMatch();
            TryRunNetworkPickupTest(FindFirstObjectByType<NetworkDroppedItem>());
            if (HasCommandLineArgument("-ucSpawnGhost"))
                FindFirstObjectByType<UltimaCinta.Ghost.GhostWorldController>()?.ActivateForRitual();
        }

        private void OnNetworkItemSpawned(NetworkDroppedItem droppedItem)
        {
            TryRunNetworkPickupTest(droppedItem);
        }

        private void TryRunNetworkPickupTest(NetworkDroppedItem droppedItem)
        {
            if (!HasCommandLineArgument("-ucPickTest")) return;
            if (_testPickAttempted || !_sceneLoaded || droppedItem == null || _runner == null || !_runner.IsRunning) return;
            var localPlayerObject = _runner.GetPlayerObject(_runner.LocalPlayer);
            if (localPlayerObject == null) return;
            _testPickAttempted = true;
            var picked = droppedItem.Interact(localPlayerObject.gameObject);
            Debug.Log($"[Fusion QA] Invitado interactuó con objeto de red: éxito={picked}.");
        }
        public void OnSceneLoadStart(NetworkRunner runner)
        {
            if (runner != _runner || _previousLoadingPriority.HasValue) return;
            // Limita el trabajo de integración por cuadro para que Fusion siga procesando la red.
            _previousLoadingPriority = Application.backgroundLoadingPriority;
            Application.backgroundLoadingPriority = UnityEngine.ThreadPriority.Low;
        }

        private void RestoreLoadingPriority()
        {
            if (!_previousLoadingPriority.HasValue) return;
            Application.backgroundLoadingPriority = _previousLoadingPriority.Value;
            _previousLoadingPriority = null;
        }
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

        private static void RefreshNetworkPlayerCount(NetworkRunner runner)
        {
            var clock = FindAnyObjectByType<UltimaCinta.Data.NightClock>();
            if (clock == null || !clock.HasStateAuthority) return;
            var count = 0;
            foreach (var player in runner.ActivePlayers) count++;
            clock.RefreshPlayerCount(count);
        }

        private static bool HasCommandLineArgument(string argument)
        {
            foreach (var commandLineArgument in Environment.GetCommandLineArgs())
                if (string.Equals(commandLineArgument, argument, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
