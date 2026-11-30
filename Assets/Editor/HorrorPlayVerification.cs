#if UNITY_EDITOR
using System;
using System.Reflection;
using UltimaCinta.Ghost;
using UltimaCinta.Interaction;
using UltimaCinta.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UltimaCinta.Editor
{
    [InitializeOnLoad]
    internal static class HorrorPlayVerification
    {
        private const string Key = "UltimaCinta.VerifyHorror";
        private static int _stage;
        private static double _started;
        private static GhostWorldController _world;
        private static SanityController _victim;
        private static int _dishRoom;
        private static readonly BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;

        static HorrorPlayVerification()
        {
            if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick;
        }

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Mansion_Generated.unity");
            SessionState.SetBool(Key, true);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            try
            {
                if (_started == 0) _started = EditorApplication.timeSinceStartup;
                if (EditorApplication.timeSinceStartup - _started > 60) throw new TimeoutException("Tiempo de QA agotado.");
                if (!_world) _world = UnityEngine.Object.FindAnyObjectByType<GhostWorldController>();
                if (!_world || !_world.CurrentType) return;
                if (!_victim) _victim = UnityEngine.Object.FindAnyObjectByType<SanityController>();
                if (!_victim) return;
                var dishes = (Transform[])Get("_dishes");
                if (dishes == null) return;
                if (_stage == 0)
                {
                    _dishRoom = Array.FindIndex(dishes, t => t != null);
                    Check(_dishRoom >= 0, "faltan superficies para loza en la mansión");
                    int serial = (int)Get("_serial");
                    typeof(GhostWorldController).GetMethod("ChooseScare", Fields).Invoke(_world, new object[] { false });
                    Check((int)Get("_serial") == serial, "evento dentro de la camioneta");
                    Debug.Log($"[QA V208] Base segura y {Array.FindAll(dishes, t => t != null).Length} platos en la escena.");
                    VerifyArchiveAndCamera();
                    Force("Rattle");
                    _stage++;
                }
                else if (_stage == 1)
                {
                    var origins = (Vector3[])Get("_dishOrigins");
                    if (dishes[_dishRoom].position == origins[_dishRoom]) return;
                    Set("_broken", 1 << _dishRoom);
                    Force("Shatter");
                    _stage++;
                }
                else if (_stage == 2)
                {
                    if (dishes[_dishRoom].gameObject.activeSelf) return;
                    Check(Array.FindAll(_world.GetComponentsInChildren<Transform>(), t => t.name == "Fragmento de loza").Length == 4, "rotura sin cuatro fragmentos únicos");
                    Force("Apparition");
                    _stage++;
                }
                else if (_stage == 3)
                {
                    if (!(Transform)Get("_apparition")) return;
                    Debug.Log("[QA V208] Movimiento, rotura persistente y aparición verificados.");
                    _victim.Die();
                    _victim.Die();
                    Check(_victim.GetComponents<PlayerDeathSequence>().Length == 1, "muerte duplicada");
                    Check(!_victim.GetComponent<FirstPersonMovementController>().enabled, "movimiento vivo activo");
                    _stage++;
                }
                else if (_stage == 4)
                {
                    if (PlayerDeathSequence.IsPlaying || !_victim.GetComponent<GhostSpectatorController>()) return;
                    Check(_victim.IsDead && _victim.GetComponent<GhostSpectatorController>().enabled, "espíritu inactivo");
                    Debug.Log("[QA V208] PASS muerte única, bloqueo del vivo y transición a espíritu.");
                    Finish(0);
                }
            }
            catch (Exception error) { Debug.LogException(error); Finish(1); }
        }

        private static void VerifyArchiveAndCamera()
        {
            var camera = _victim.GetComponentInChildren<Camera>();
            var resources = _victim.GetComponent<UltimaCinta.CameraSystem.CameraResourceController>();
            Check(camera && resources, "cámara o recursos ausentes");
            int layer = LayerMask.GetMask("Ghost");
            var inventory = _victim.GetComponent<PlayerInventory>();
            var supply = Array.Find(UnityEngine.Object.FindObjectsByType<UltimaCinta.Interaction.PickupInteractable>(),
                p => p.Item && p.Item.DisplayName.Equals("camcorder", StringComparison.OrdinalIgnoreCase));
            Check(supply && (inventory.HasCamcorder || supply.Interact(_victim.gameObject)), "falta camcorder");
            if (resources.NightVisionEnabled) resources.ToggleNightVision();
            Check((camera.cullingMask & layer) == 0, "fantasma visible con cámara normal");
            resources.ToggleNightVision();
            Check((camera.cullingMask & layer) != 0, "fantasma invisible en infrarrojo");
            resources.ToggleNightVision();
            Check((camera.cullingMask & layer) == 0, "la capa no se ocultó al apagar el infrarrojo");
            var stations = UnityEngine.Object.FindObjectsByType<UltimaCinta.Interaction.ArchiveInscription>();
            Check(stations.Length == 6, "número de inscripciones o sellos incorrecto");
            foreach (var station in stations) if (!station.seal) Check(station.Interact(_victim.gameObject), "inscripción ilegible");
            for (int step = 0; step < 4; step++)
            {
                int stationId = _world.EchoStation(step);
                _world.SignalEcho((stationId + 1) % 3);
                Check(_world.Echo == step, "se aceptó un transmisor incorrecto");
                var key = Array.Find(UnityEngine.Object.FindObjectsByType<TransmitterKey>(), k => k.note.symbol == stationId);
                Check(key && key.Interact(_victim.gameObject) && _world.Echo == step + 1, "falló el relevo individual");
            }
            Debug.Log("[Ecos QA] PASS telégrafo y retorno individual.");
            int first = _world.ArchiveSymbol(_world.Reversed ? 2 : 0);
            if (_world.HasTuningDesk)
            {
                _world.TouchArchive(first,true);
                Check(_world.Seals==0, "admitió sellos con canales incorrectos");
                var dials = UnityEngine.Object.FindObjectsByType<ArchiveTuningDial>();
                Check(dials.Length==3, "faltan canales");
                foreach (var dial in dials)
                    for (int i=0; i<_world.Frequency(dial.channel); i++)
                        Check(dial.Interact(_victim.gameObject), "no giró la rueda");
                Check(_world.Tuned, "sintonía individual incompleta");
                Debug.Log("[Taller QA] PASS tres canales con un investigador.");
                VerifyFilmCheckpoint();
            }
            _world.TouchArchive((first+1)%3,true);
            Check(_world.Seals==0, "admitió un sello incorrecto");
            for (int i=0;i<3;i++)
            {
                int symbol = _world.ArchiveSymbol(_world.Reversed ? 2-i : i);
                var seal = Array.Find(stations, station => station.seal && station.symbol == symbol);
                Check(seal.Interact(_victim.gameObject), "sello inutilizable");
            }
            Check(_world.Seals==3 && _world.ReadPages==7, "puzle sin resolver");
            Debug.Log("[Archivo QA] PASS camcorder normal, visión nocturna, apagado, seis estaciones y solución del puzle.");
        }

        private static void VerifyFilmCheckpoint()
        {
            // An unreachable chapter ID isolates this round trip from all eight campaign saves.
            const int testChapter=78143;
            string key="ultima-cinta.archivo.metraje."+testChapter;
            int chapter=_world.Chapter;
            var start=typeof(GhostWorldController).GetMethod("StartFootage",Fields);
            var save=typeof(GhostWorldController).GetMethod("SaveFootage",Fields);
            bool existed=PlayerPrefs.HasKey(key);
            int before=PlayerPrefs.GetInt(key,0);
            try
            {
                PlayerPrefs.DeleteKey(key);
                start.Invoke(_world,new object[]{testChapter,false});
                int goal=_world.Config.ChapterFootageSeconds;
                Check(goal==3600,"duración de cinta incorrecta");
                Set("localFilm",goal-1); Set("observedFilm",goal-1);
                Check(!_world.FootageComplete,"capítulo adelantado");
                save.Invoke(_world,null);
                start.Invoke(_world,new object[]{testChapter,false});
                Check((int)Get("localFilm")==goal-1,"el metraje no se reanudó");
                Set("localFilm",goal);
                Check(_world.FootageComplete,"la cinta completa no habilita el capítulo");
                Debug.Log("[Taller QA] PASS límite de 3600 s y reanudación de una cinta parcial.");
            }
            finally
            {
                if(existed) PlayerPrefs.SetInt(key,before); else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                start.Invoke(_world,new object[]{chapter,false});
            }
        }

        private static void Force(string kind)
        {
            var field = typeof(GhostWorldController).GetField("_kind", Fields);
            field.SetValue(_world, Enum.Parse(field.FieldType, kind));
            Set("_room", _dishRoom);
            Set("_serial", (int)Get("_serial") + 1);
            Set("_offlineEnds", Time.time + _world.Config.scareDuration);
        }

        private static object Get(string name) => typeof(GhostWorldController).GetField(name, Fields).GetValue(_world);
        private static void Set(string name, object value) => typeof(GhostWorldController).GetField(name, Fields).SetValue(_world, value);
        private static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
        private static void Finish(int code)
        {
            SessionState.EraseBool(Key);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(code);
        }
    }
}
#endif
