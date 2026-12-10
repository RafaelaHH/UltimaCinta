using System.Collections.Generic;
using System.Linq;
using UltimaCinta.Data;
using UltimaCinta.Interaction;
using UnityEngine;

namespace UltimaCinta.Ghost
{
    [DisallowMultipleComponent]
    public sealed class GhostJournal : MonoBehaviour
    {
        private enum JournalSection { Tareas, Evidencias, Fantasmas, Ritual, Equipo, Notas, Cartas, Controles }
        private static readonly string[] SectionLabels = { "MISIONES", "EVIDENCIAS", "FANTASMAS", "RITUAL", "EQUIPO", "NOTAS", "CARTAS", "CONTROLES" };
        private static readonly GhostEvidence[] AllEvidence = (GhostEvidence[])System.Enum.GetValues(typeof(GhostEvidence));

        [SerializeField] private GhostType[] catalog = new GhostType[0];
        private readonly HashSet<GhostEvidence> _marked = new HashSet<GhostEvidence>();
        private readonly List<GhostType> _candidateBuffer = new List<GhostType>();
        private readonly List<InventoryItem> _checklistItems = new();
        private Vector2 _equipmentScroll;
        private readonly string[] _testimonyLocations = { "comedor", "estudio", "biblioteca" };
        private JournalSection _section;
        private bool _open;
        private UltimaCinta.UI.TapeObjectives objectives;
        private bool _movementWasEnabled;
        private bool _lookWasEnabled;
        private bool _interactionWasEnabled;
        private UltimaCinta.Player.FirstPersonMovementController _movement;
        private UltimaCinta.Player.FirstPersonLookController _look;
        private UltimaCinta.Interaction.PlayerInteractionController _interaction;
        private UltimaCinta.Player.PlayerInventory _inventory;
        private GhostWorldController _sharedWorld;
        private GhostType _localSelectedGhost;
        private GhostType _viewedDossier;
        public GhostType SelectedGhost
        {
            get => _sharedWorld != null ? _sharedWorld.SelectedGhost : _localSelectedGhost;
            private set
            {
                if (_sharedWorld != null) _sharedWorld.SelectGhost(value);
                else _localSelectedGhost = value;
            }
        }
        public IReadOnlyCollection<GhostEvidence> MarkedEvidence => _marked;

        internal void ReportShelter() => _sharedWorld?.EnterSoloShelter();

        private void Update()
        {
            if (_sharedWorld == null) _sharedWorld = FindAnyObjectByType<GhostWorldController>();
            SyncSharedJournal();
            if (UnityEngine.InputSystem.Keyboard.current?.jKey.wasPressedThisFrame != true) return;
            if (_open) SetOpen(false);
            else if (HasJournal()) SetOpen(true);
            else _inventory?.ShowMessage("Recoge el diario en la camioneta.");
        }

        private void Awake()
        {
            foreach (var station in FindObjectsByType<ArchiveInscription>())
                if (!station.seal && !string.IsNullOrEmpty(station.location) && station.gameObject.scene == gameObject.scene)
                    _testimonyLocations[station.symbol] = station.location;
            _movement = GetComponent<UltimaCinta.Player.FirstPersonMovementController>();
            _look = GetComponent<UltimaCinta.Player.FirstPersonLookController>();
            _interaction = GetComponent<UltimaCinta.Interaction.PlayerInteractionController>();
            _inventory = GetComponent<UltimaCinta.Player.PlayerInventory>();
            _sharedWorld = FindAnyObjectByType<GhostWorldController>();
            objectives = gameObject.AddComponent<UltimaCinta.UI.TapeObjectives>();
        }

        public bool OpenFromVan()
        {
            if (!HasJournal()) return false;
            _section = JournalSection.Tareas;
            SetOpen(true);
            return true;
        }

        public void MarkEvidence(GhostEvidence evidence)
        {
            if (_sharedWorld != null) _sharedWorld.MarkEvidence(evidence);
            else _marked.Add(evidence);
        }

        private void SyncSharedJournal()
        {
            if (_sharedWorld == null) return;
            var mask = _sharedWorld.MarkedEvidenceMask;
            foreach (var evidence in AllEvidence)
            {
                if ((mask & (1 << (int)evidence)) != 0) _marked.Add(evidence);
                else _marked.Remove(evidence);
            }
        }

        private void OnGUI()
        {
            if (!_open)
            {
                DrawJournalPrompt();
                return;
            }

            if (_sharedWorld && _sharedWorld.LocalHunter)
            {
                DrawHunterJournal();
                return;
            }
            var previousColor = GUI.color;
            var previousMatrix = GUI.matrix;
            var previousDepth = GUI.depth;
            GUI.depth = -100;
            GUI.color = new Color(0f, 0f, 0f, 0.62f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            const float panelWidth = 900f, panelHeight = 570f;
            float scale = Mathf.Min(1f, (Screen.width - 16f) / panelWidth, (Screen.height - 16f) / panelHeight);
            GUIUtility.ScaleAroundPivot(Vector2.one * scale, Vector2.zero);
            var panel = new Rect((Screen.width / scale - panelWidth) * 0.5f, (Screen.height / scale - panelHeight) * 0.5f, panelWidth, panelHeight);
            GUI.color = new Color(0.32f, 0.22f, 0.14f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            var page = new Rect(panel.x + 10f, panel.y + 10f, panel.width - 20f, panel.height - 20f);
            GUI.color = new Color(0.91f, 0.84f, 0.68f);
            GUI.DrawTexture(page, Texture2D.whiteTexture);
            GUI.color = Color.white;

            var ink = new Color(0.18f, 0.14f, 0.10f);
            var title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 24, fontStyle = FontStyle.Bold };
            title.normal.textColor = ink;
            GUI.Label(new Rect(page.x + 22f, page.y + 10f, page.width - 44f, 36f), "DIARIO DE CAMPO", title);
            GUI.DrawTexture(new Rect(page.x + 22f, page.y + 49f, page.width - 44f, 2f), Texture2D.whiteTexture);

            var nav = new Rect(page.x + 18f, page.y + 66f, 168f, page.height - 112f);
            var content = new Rect(nav.xMax + 16f, nav.y, page.width - nav.width - 52f, nav.height);
            DrawNavigation(nav, ink);
            GUI.color = new Color(0.42f, 0.31f, 0.20f, 0.38f);
            GUI.Box(new Rect(content.x - 8f, content.y, 1f, content.height), GUIContent.none);
            GUI.color = Color.white;

            switch (_section)
            {
                case JournalSection.Tareas: DrawTasks(content, ink); break;
                case JournalSection.Evidencias: DrawEvidenceSection(content, ink); break;
                case JournalSection.Fantasmas: DrawGhostSection(content, ink); break;
                case JournalSection.Ritual: DrawRitualSection(content, ink); break;
                case JournalSection.Equipo: DrawEquipmentSection(content, ink); break;
                case JournalSection.Controles: DrawControls(content, ink); break;
                case JournalSection.Cartas: DrawLetters(content, ink); break;
                case JournalSection.Notas: DrawNotesSection(content, ink); break;
            }

            var footer = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = 13 };
            footer.normal.textColor = ink;
            GUI.Label(new Rect(page.x + 20f, page.yMax - 34f, page.width - 180f, 22f), "ÚLTIMA CINTA  ·  Registro de campo", footer);
            if (GUI.Button(new Rect(page.xMax - 126f, page.yMax - 40f, 106f, 30f), "Cerrar [J]")) SetOpen(false);
            GUI.color = previousColor;
            GUI.matrix = previousMatrix;
            GUI.depth = previousDepth;
        }

        private void DrawHunterJournal()
        {
            var savedMatrix = GUI.matrix;
            var savedColor = GUI.color;
            var savedDepth = GUI.depth;
            GUI.depth = -100;
            GUI.color = new Color(.015f, .022f, .028f, .86f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            float scale = Mathf.Min(1.25f, (Screen.width - 24f) / 690f, (Screen.height - 20f) / 365f);
            var offset = new Vector3((Screen.width - 690f * scale) / 2, (Screen.height - 365f * scale) / 2);
            GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, Vector3.one * scale);
            GUI.color = new Color(.09f, .12f, .14f);
            GUI.DrawTexture(new Rect(0, 0, 690, 365), Texture2D.whiteTexture);
            GUI.color = Color.white;
            var type = _sharedWorld.CurrentType;
            var heading = new GUIStyle(GUI.skin.label) { fontSize = 25, fontStyle = FontStyle.Bold };
            var body = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            var accent = new GUIStyle(body) { fontStyle = FontStyle.Bold };
            accent.normal.textColor = new Color(.68f,.84f,.83f);
            GUI.Label(new Rect(24,16,440,36), "Diario del fantasma", heading);
            if (GUI.Button(new Rect(566,20,100,28), "Cerrar [J]")) SetOpen(false);
            if (type && type.Portrait) GUI.DrawTexture(new Rect(24,68,153,187), type.Portrait, ScaleMode.ScaleToFit);
            if (type) GUI.Label(new Rect(24,260,180,32), type.DisplayName, accent);
            string symbol = ArchiveInscription.Symbols[_sharedWorld.RelicSeal];
            bool armed = _sharedWorld.HunterArmed;
            GUI.Label(new Rect(204,68,454,30), _sharedWorld.ReadyToLeave ? "Expulsión" : armed ? "Cacería" : "El fragmento", heading);
            GUI.Label(new Rect(204,108,454,68), _sharedWorld.ReadyToLeave ? "Los investigadores completaron el ritual." :
                armed ? "1.er agarre: minijaula. 2.º: prisión lejana con rescate. 3.º: lo llevas vivo. Clic derecho para matar o clic izquierdo para encerrarlo." :
                "Busca el sello de " + symbol + " en la galería. Recoge el fragmento con E para poder atacar.", body);
            GUI.Label(new Rect(204,182,450,28), "Traslado por la casa [T]", accent);
            GUI.Label(new Rect(204,214,450,60), _sharedWorld.HunterParalyzed ? "La protección te tiene inmóvil." :
                _sharedWorld.ReadyToLeave ? "El ritual ha sellado tu poder." :
                _sharedWorld.CanPass ? "Disponible. Al aparecer en otra sala, el golpe alerta a los investigadores." :
                "Tu poder se está recuperando.", body);
            GUI.Label(new Rect(24,309,642,45), "B · " + _sharedWorld.PowerName + " (" + Mathf.CeilToInt(_sharedWorld.PowerWait) + " s). " + _sharedWorld.PowerGuide + " R · Asustar (" + Mathf.CeilToInt(_sharedWorld.FearWait) + " s). 0 s = disponible.", body);
            GUI.matrix = savedMatrix;
            GUI.color = savedColor;
            GUI.depth = savedDepth;
        }

        private void DrawJournalPrompt()
        {
            if (HasJournal())
            {
                if (GUI.Button(new Rect(Screen.width - 132f, 18f, 112f, 34f), "Diario [J]")) SetOpen(true);
                return;
            }

            var prompt = new Rect(Screen.width - 355f, Screen.height - 60f, 340f, 30f);
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.Box(prompt, GUIContent.none);
            GUI.color = Color.white;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16, fontStyle = FontStyle.Bold };
            GUI.Label(prompt, "DIARIO · Recógelo en la camioneta [E]", style);
        }

        private void DrawNavigation(Rect area, Color ink)
        {
            int row = 0;
            for (var index = 0; index < SectionLabels.Length; index++)
            {
                var section = (JournalSection)index;
                if ((!_sharedWorld || !_sharedWorld.JournalUnlocked) && section != JournalSection.Tareas && section != JournalSection.Controles) continue;
                if (_sharedWorld && _sharedWorld.UsesTapeInvestigation &&
                    ((section == JournalSection.Cartas && _sharedWorld.TapeStage < 3 && !_sharedWorld.Possessed) ||
                     (section == JournalSection.Ritual && _sharedWorld.Seals < 3))) continue;
                var button = new Rect(area.x, area.y + row++ * 52f, area.width, 42f);
                var style = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = _section == section ? FontStyle.Bold : FontStyle.Normal };
                var tabColor = GUI.color;
                GUI.color = _section == section ? new Color(0.65f, 0.51f, 0.32f) : new Color(0.78f, 0.70f, 0.53f);
                if (GUI.Button(button, SectionLabels[index], style)) _section = section;
                GUI.color = tabColor;
            }
        }

        private void DrawControls(Rect area, Color ink)
        {
            DrawSectionTitle(area, "Controles", "Teclado y ratón · La cámara personal se equipa al aparecer.", ink);
            var style = BodyStyle(ink);
            string[] lines = {
                "W A S D   Moverte     ·     Ratón   Mirar     ·     Rueda   Zoom",
                "Mayús izquierda   Correr     ·     C   Agacharte",
                "E   Interactuar, abrir, recoger o entrar y salir de un escondite",
                "R   Grabar / detener     ·     N   Visión nocturna     ·     F   Linterna",
                "1 / 2 / 3   Elegir ranura     ·     Q   Usar     ·     G   Soltar",
                "V mantenida   Hablar por proximidad     ·     J   Abrir o cerrar el diario",
                "Tab   Cambiar planta en el tablero     ·     M   Cerrar el tablero",
                "Intro   Cerrar tutorial     ·     Esc   Pausa u omitir cinemática",
                "Clic izquierdo   Atacar como poseído o alterar una luz como espíritu",
                "F3   Diagnóstico multijugador"
            };
            for(int i=0;i<lines.Length;i++)
                GUI.Label(new Rect(area.x+12,area.y+73+i*32,area.width-24,31),lines[i],style);
        }

        private void DrawLetters(Rect area, Color ink)
        {
            DrawSectionTitle(area, "Correspondencia familiar", "Fragmentos recuperados por tu equipo.", ink);
            if (!_sharedWorld) return;
            var style = BodyStyle(ink);
            style.wordWrap = true;
            float y = area.y + 76;
            for (int i = 0; i < 3; i++)
            {
                var text = (_sharedWorld.ReadPages & (1 << i)) != 0 ? _sharedWorld.Letter(i) : "Aún falta esta carta.";
                GUI.Label(new Rect(area.x + 14, y, area.width - 28, 58), _testimonyLocations[i] + " · " + text, style);
                y += 60;
            }
            if (_sharedWorld.SingleAltarRound)
            {
                string hint = _sharedWorld.PairsPending ? _sharedWorld.PairHint : _sharedWorld.Seals == 3 ? "Archivo abierto." : _sharedWorld.ReadPages == 7 ? "Reúnan dos investigadores para encender los altares." :
                    "Busquen las tres cartas y lean cada una con E. Pueden repartirse las salas.";
                GUI.Label(new Rect(area.x + 14, y, area.width - 28, 90), hint, style);
                return;
            }
            string reward = _sharedWorld.Echo >= 2 ? $"Canales descifrados: {_sharedWorld.Frequency(0)} / {_sharedWorld.Frequency(1)} / {_sharedWorld.Frequency(2)}." : "";
            if (_sharedWorld.Echo >= 4)
                for (int i = 0; i < 3; i++)
                    reward += "  " + (i+1) + " · " + ArchiveInscription.Symbols[_sharedWorld.ArchiveSymbol(_sharedWorld.Reversed ? 2-i : i)];
            GUI.Label(new Rect(area.x + 14, y, area.width - 28, 90), _sharedWorld.EchoHint + " " + reward, style);
        }

        private void DrawTasks(Rect area, Color ink)
        {
            if (!_sharedWorld || !_sharedWorld.JournalUnlocked)
            {
                DrawSectionTitle(area, "Misiones", "La llegada", ink);
                DrawCallout(new Rect(area.x + 14, area.y + 80, area.width - 28, 82),
                    objectives ? objectives.IntroObjective : "Explora la casa.", ink);
                return;
            }
            DrawSectionTitle(area, "La última grabación", _sharedWorld ? $"Cinta {_sharedWorld.Chapter + 1}/8 · {_sharedWorld.ChapterTitle}" : "Reconstruid el mensaje de la familia.", ink);
            if (!_sharedWorld) return;
            DrawCallout(new Rect(area.x + 14, area.y + 80, area.width - 28, 100),
                objectives ? objectives.CurrentObjective : "Consulta el monitor de la camioneta.", ink);
            if (_sharedWorld.ReadPages == 7 && !_sharedWorld.PairsPending && _sharedWorld.Seals < 3)
                DrawArchiveNote(new Rect(area.x + 14, area.y + 192, area.width - 28, area.height - 196), ink);
        }

        private void DrawArchiveNote(Rect area, Color ink)
        {
            GUI.Label(new Rect(area.x, area.y, area.width, 30), "Nota de la galería", SectionStyle(ink));
            float y = area.y + 34;
            var style = BodyStyle(ink);
            void Line(string text)
            {
                float height = style.CalcHeight(new GUIContent(text), area.width);
                GUI.Label(new Rect(area.x, y, area.width, height), text, style);
                y += height + 3;
            }
            if (_sharedWorld.HasTuningDesk)
            {
                Line("Apunta a la rueda que hay encima de cada sello. Pulsa E para avanzar una posición por toque.");
                for (int channel = 0; channel < 3; channel++)
                {
                    int actual = _sharedWorld.Dial(channel);
                    int target = _sharedWorld.Frequency(channel);
                    string instruction = actual == target ? "Listo" : $"Gira hasta {target}";
                    Line($"Canal {channel + 1} · {ArchiveInscription.Symbols[channel]} · Posición {actual} · {instruction}");
                }
            }
            int seals = _sharedWorld.Seals;
            int SymbolAt(int step) => _sharedWorld.ArchiveSymbol(_sharedWorld.Reversed ? 2 - step : step);
            string NameAt(int step) => ArchiveInscription.Symbols[SymbolAt(step)];
            Line($"Orden de los sellos: {NameAt(0)} → {NameAt(1)} → {NameAt(2)}.");
            Line(_sharedWorld.Tuned ? $"Apunta al sello {NameAt(seals)} y pulsa E. Sellos colocados: {seals}/3." :
                "Cuando los tres canales indiquen «Listo», apunta a cada sello y pulsa E en el orden anotado.");
        }

        private void DrawEvidenceSection(Rect area, Color ink)
        {
            DrawSectionTitle(area, "Evidencias", "Pulsa R para grabar. Sigue el punto azul, apunta al objeto y pulsa E para medir con REC activo.", ink);
            var lineStyle = BodyStyle(ink);
            var y = area.y + 80f;
            int seen = _sharedWorld ? _sharedWorld.MarkedEvidenceMask | _sharedWorld.ExcludedMask : 0;
            int next = 0;
            while (next < AllEvidence.Length && (seen & (1 << next)) != 0) next++;
            foreach (var evidence in AllEvidence)
            {
                if (_sharedWorld && _sharedWorld.UsesTapeInvestigation && (int)evidence != next &&
                    (seen & (1 << (int)evidence)) == 0) continue;
                bool excluded = _sharedWorld && (_sharedWorld.ExcludedMask & (1 << (int)evidence)) != 0;
                string state = _marked.Contains(evidence) ? "Confirmada" : excluded ? "Descartada" : "Sin medir";
                GUI.Label(new Rect(area.x + 14, y, area.width - 28, 20), state + " · " + EvidenceLabel(evidence), lineStyle);
                GUI.Label(new Rect(area.x + 14, y + 19, area.width - 28, 23), EvidenceTerminal.Guide(evidence), lineStyle);
                DrawRule(area.x + 14f, y + 43f, area.width - 28f);
                y += 48f;
            }
            DrawCallout(new Rect(area.x + 14f, area.yMax - 92f, area.width - 28f, 64f),
                $"Evidencias registradas: {_marked.Count} de 5.\nAbre FANTASMAS para reducir la lista de sospechosos.", ink);
        }

        private void DrawGhostSection(Rect area, Color ink)
        {
            var candidates = GetCandidates();
            DrawSectionTitle(area, "Identificación de fantasmas", $"Quedan {candidates.Count} de {catalog.Length} posibles. Abre un expediente para leer su historia.", ink);
            var style = BodyStyle(ink);
            var y = area.y + 74f;
            foreach (var ghost in catalog)
            {
                if (!ghost) continue;
                string status = candidates.Contains(ghost) ? "posible" : "descartado";
                if (SelectedGhost == ghost && Matches(ghost)) status = "señalado por el equipo";
                if (GUI.Button(new Rect(area.x + 14, y, area.width - 28, 30), ghost.DisplayName + "   ·   " + status))
                    _viewedDossier = ghost;
                y += 34;
            }
            var profile = _viewedDossier ? _viewedDossier : SelectedGhost ? SelectedGhost : catalog.FirstOrDefault();
            if (!profile) return;
            style.wordWrap = true;
            var photo = new Rect(area.x + 14, y, 127, 127);
            bool revealed = _sharedWorld && profile == _sharedWorld.CurrentType &&
                (_sharedWorld.RitualFury || _sharedWorld.RitualVictory || _sharedWorld.RitualWave > 0 ||
                 (_sharedWorld.ReadyToLeave && !_sharedWorld.Possessed));
            var image = revealed ? profile.Portrait : profile.Silhouette;
            if (image) GUI.DrawTexture(photo, image, ScaleMode.ScaleToFit);
            float left = photo.xMax + 14f;
            float width = area.xMax - left - 14f;
            GUI.Label(new Rect(left, y, width, 30), profile.DisplayName, SectionStyle(ink));
            y += 32;
            GUI.Label(new Rect(left, y, width, 62), GhostWorldController.Dossier(profile), style);
            y += 65;
            GUI.Label(new Rect(left, y, width, 45), "Huellas habituales · " + string.Join(" / ", profile.Evidences.Select(EvidenceLabel)), style);
            if (Matches(profile) && GUI.Button(new Rect(area.x + 14, y + 48, area.width - 28, 34), "Señalar a " + profile.DisplayName + " como sospechoso"))
                SelectedGhost = profile;
        }

        private void DrawRitualSection(Rect area, Color ink)
        {
            DrawSectionTitle(area, "Objetos de ritual", "Consulta los objetos asociados al sospechoso actual.", ink);
            var y = area.y + 82f;
            var lineStyle = BodyStyle(ink);
            if (SelectedGhost == null || !Matches(SelectedGhost))
            {
                DrawCallout(new Rect(area.x + 14f, y, area.width - 28f, 62f), "Primero selecciona un sospechoso en la sección FANTASMAS.", ink);
                return;
            }
            GUI.Label(new Rect(area.x + 14f, y, area.width - 28f, 30f), SelectedGhost.DisplayName.ToUpperInvariant(), SectionStyle(ink));
            y += 40f;
            var items = SelectedGhost.RitualItems;
            if (items == null || items.Count == 0)
            {
                GUI.Label(new Rect(area.x + 14f, y, area.width - 28f, 32f), "Sin objetos de ritual registrados.", lineStyle);
                return;
            }
            foreach (var item in items)
            {
                if (item == null) continue;
                DrawChecklistItem(new Rect(area.x + 18f, y, area.width - 36f, 32f), item, lineStyle);
                y += 38f;
            }
        }

        private void DrawEquipmentSection(Rect area, Color ink)
        {
            DrawSectionTitle(area, "Equipo recogido", "Los objetos tachados ya pasaron por tu inventario.", ink);
            if (_checklistItems.Count == 0)
            {
                foreach (var pickup in FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include))
                    if (pickup.gameObject.scene == gameObject.scene && pickup.Item != null &&
                        !_checklistItems.Contains(pickup.Item))
                        _checklistItems.Add(pickup.Item);
                _checklistItems.Sort((first, second) => string.Compare(FriendlyItemName(first), FriendlyItemName(second),
                    System.StringComparison.CurrentCultureIgnoreCase));
            }
            if (_inventory != null)
                foreach (var item in _inventory.CollectedItems)
                    if (item != null && !_checklistItems.Contains(item)) _checklistItems.Add(item);

            var viewport = new Rect(area.x + 14f, area.y + 73f, area.width - 28f, area.height - 75f);
            var width = Mathf.Max(40f, viewport.width - 18f);
            var body = new Rect(0f, 0f, width, _checklistItems.Count * 31f);
            _equipmentScroll = GUI.BeginScrollView(viewport, _equipmentScroll, body);
            var style = BodyStyle(ink);
            for (var index = 0; index < _checklistItems.Count; index++)
                DrawChecklistItem(new Rect(4f, index * 31f, width - 8f, 30f), _checklistItems[index], style);
            GUI.EndScrollView();
        }

        private void DrawChecklistItem(Rect rect, InventoryItem item, GUIStyle style)
        {
            var collected = _inventory != null && _inventory.HasCollected(item);
            var name = FriendlyItemName(item);
            var label = new Rect(rect.x + 25f, rect.y, rect.width - 25f, rect.height);
            GUI.Label(rect, collected ? "✓" : "○", style);
            GUI.Label(label, name, style);
            if (!collected) return;

            var previousColor = GUI.color;
            GUI.color = style.normal.textColor;
            var width = Mathf.Min(label.width, style.CalcSize(new GUIContent(name)).x);
            GUI.DrawTexture(new Rect(label.x, label.y + style.fontSize * 0.63f, width, 2f), Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        private static string FriendlyItemName(InventoryItem item) => item.DisplayName switch
        {
            "KEY_UPPER" => "Llave del primer piso",
            "KEY_BASEMENT" => "Llave del sótano",
            "FUSE" => "Fusible",
            "medidoremf" => "Medidor EMF",
            "termometro" => "Termómetro",
            "librodeescritura" => "Libro de escritura",
            "bateria" => "Batería",
            _ => item.DisplayName
        };

        private void DrawNotesSection(Rect area, Color ink)
        {
            DrawSectionTitle(area, "Notas de investigación", "Resumen de lo que el equipo ha registrado en esta sesión.", ink);
            var y = area.y + 82f;
            var lineStyle = BodyStyle(ink);
            GUI.Label(new Rect(area.x + 14f, y, area.width - 28f, 30f), $"Evidencias confirmadas: {_marked.Count} / 5", SectionStyle(ink));
            y += 42f;
            foreach (var evidence in _marked)
            {
                GUI.Label(new Rect(area.x + 18f, y, area.width - 36f, 26f), "• " + EvidenceLabel(evidence), lineStyle);
                y += 30f;
            }
            y += 10f;
            DrawRule(area.x + 14f, y, area.width - 28f);
            y += 16f;
            GUI.Label(new Rect(area.x + 14f, y, area.width - 28f, 28f),
                SelectedGhost != null && Matches(SelectedGhost) ? "Sospechoso señalado: " + SelectedGhost.DisplayName : "Sospechoso señalado: ninguno",
                SectionStyle(ink));
            y += 40f;
            GUI.Label(new Rect(area.x + 14f, y, area.width - 28f, 28f), "Coincidencias posibles", SectionStyle(ink));
            y += 32f;
            var candidates = GetCandidates();
            foreach (var ghost in candidates)
            {
                if (y > area.yMax - 8f) break;
                GUI.Label(new Rect(area.x + 18f, y, area.width - 36f, 25f), "• " + ghost.DisplayName, lineStyle);
                y += 28f;
            }
        }

        private List<GhostType> GetCandidates()
        {
            _candidateBuffer.Clear();
            if (catalog == null) return _candidateBuffer;
            foreach (var ghost in catalog)
                if (ghost != null && Matches(ghost)) _candidateBuffer.Add(ghost);
            return _candidateBuffer;
        }

        private static void DrawSectionTitle(Rect area, string heading, string description, Color ink)
        {
            GUI.Label(new Rect(area.x + 14f, area.y + 2f, area.width - 28f, 32f), heading, SectionStyle(ink));
            GUI.Label(new Rect(area.x + 14f, area.y + 34f, area.width - 28f, 30f), description, BodyStyle(ink));
        }

        private static void DrawCallout(Rect rect, string message, Color ink)
        {
            var previousColor = GUI.color;
            GUI.color = new Color(0.52f, 0.42f, 0.29f, 0.24f);
            GUI.Box(rect, GUIContent.none);
            GUI.color = previousColor;
            var style = BodyStyle(ink);
            style.alignment = TextAnchor.MiddleLeft;
            GUI.Label(new Rect(rect.x + 10f, rect.y + 6f, rect.width - 20f, rect.height - 12f), message, style);
        }

        private static void DrawRule(float x, float y, float width)
        {
            var previousColor = GUI.color;
            GUI.color = new Color(0.42f, 0.31f, 0.20f, 0.34f);
            GUI.DrawTexture(new Rect(x, y, width, 1f), Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        private static GUIStyle BodyStyle(Color ink)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            style.normal.textColor = ink;
            return style;
        }

        private static GUIStyle SectionStyle(Color ink)
        {
            var style = BodyStyle(ink);
            style.fontSize = 18;
            style.fontStyle = FontStyle.Bold;
            return style;
        }

        private void SetOpen(bool open)
        {
            if (_open == open) return;
            _open = open;
            if (open)
            {
                _section = JournalSection.Tareas;
                _movementWasEnabled = _movement != null && _movement.enabled;
                _lookWasEnabled = _look != null && _look.enabled;
                _interactionWasEnabled = _interaction != null && _interaction.enabled;
                if (_movement != null) _movement.enabled = false;
                if (_look != null) _look.enabled = false;
                if (_interaction != null) _interaction.enabled = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                var isDead = TryGetComponent<SanityController>(out var sanity) && sanity.IsDead;
                if (_movement != null) _movement.enabled = _movementWasEnabled && !isDead;
                if (_look != null) _look.enabled = _lookWasEnabled && !isDead;
                if (_interaction != null) _interaction.enabled = _interactionWasEnabled && !isDead;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private bool Matches(GhostType ghost)
        {
            if (_sharedWorld && ghost.Evidences.Any(e => (_sharedWorld.ExcludedMask & (1 << (int)e)) != 0)) return false;
            foreach (var evidence in _marked)
                if (!ghost.Evidences.Contains(evidence)) return false;
            return true;
        }

        private bool HasJournal() => (_sharedWorld && (_sharedWorld.LocalHunter || _sharedWorld.UsesTapeInvestigation)) || (_inventory && _inventory.HasJournal);

        private static string EvidenceLabel(GhostEvidence evidence) => evidence switch
        {
            GhostEvidence.Apparition => "Aparición",
            GhostEvidence.EmfLevelFive => "EMF nivel 5",
            GhostEvidence.FreezingTemperature => "Temperatura bajo cero",
            GhostEvidence.Writing => "Libro de escritura",
            GhostEvidence.Orbs => "Orbes",
            _ => evidence.ToString()
        };
    }
}
