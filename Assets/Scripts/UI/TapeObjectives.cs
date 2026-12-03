using UltimaCinta.CameraSystem;
using UltimaCinta.Data;
using UltimaCinta.Ghost;
using UltimaCinta.Interaction;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.UI
{
    internal sealed class TapeObjectives : MonoBehaviour
    {
        private GhostWorldController world;
        private CameraResourceController cameraResource;
        private SanityController sanity;
        private NetworkPlayerAvatar avatar;
        private NightClock clock;
        private GUIStyle objectiveStyle;
        private VanSupplyInteractable van;

        private void Awake()
        {
            world = FindAnyObjectByType<GhostWorldController>();
            clock = FindAnyObjectByType<NightClock>();
            van = FindAnyObjectByType<VanSupplyInteractable>();
            cameraResource = GetComponent<CameraResourceController>();
            sanity = GetComponent<SanityController>();
            avatar = GetComponent<NetworkPlayerAvatar>();
        }

        private void OnGUI()
        {
            if (!world || !world.UsesTapeInvestigation || !world.CurrentType || !clock || clock.HasEnded ||
                !sanity || sanity.IsDead || world.LocalHunter || Cursor.lockState != CursorLockMode.Locked ||
                (avatar && avatar.IsNetworkStarted && !avatar.IsLocalPlayer)) return;

            string objective;
            if (world.ReadyToLeave)
                objective = world.DepartureReviewed ? "Reúne a los supervivientes y pulsa E en el puesto de salida." :
                    "Vuelve a la camioneta. Revisa la cinta final en el monitor.";
            else if (world.Possessed)
                objective = world.Seals < 3 ? "Resuelve los tres sellos de la galería." : "Regresa a la camioneta.";
            else if (world.TapeStage == 1)
                objective = "Fragmento capturado. Vuelve al monitor de la camioneta y rebobina.";
            else if (world.TapeStage == 2)
                objective = "Recupera la pieza " + TapeTrace.Place(world.TraceDestination) + ".";
            else if (world.ConfirmedEvidence < world.RequiredEvidence)
                objective = $"Comprueba las estaciones del diario [J]. Evidencias válidas {world.ConfirmedEvidence}/{world.RequiredEvidence}.";
            else if (world.TapeStage == 0)
                objective = "Pulsa R y vuelve a medir las estaciones que dieron positivo hasta capturar el fragmento.";
            else if (world.SelectedGhost != world.CurrentType)
                objective = "Señala al sospechoso en J → Fantasmas.";
            else if (world.ReadPages != 7)
                objective = "Lee los testimonios del comedor, el estudio y la biblioteca. Consulta Cartas.";
            else if (world.Seals < 3)
                objective = "Sintoniza la frecuencia del archivo y resuelve los tres sellos de la galería.";
            else if (!world.RitualActive)
                objective = "Lleva las tres ofrendas al sótano y enciende las velas.";
            else objective = "Sobrevive a las tres oleadas del ritual.";

            if (world.TapeStage == 0 && world.ConfirmedEvidence == 0 && cameraResource && !cameraResource.IsRecording &&
                van && van.ContainsInvestigator(transform.position))
                objective = "Recoge instrumentos. Abre J para localizar las pruebas y pulsa R para grabar.";

            float width = Mathf.Min(320, Screen.width * .31f);
            var panel = new Rect(20, Screen.height * .4f, width, 91);
            GameMenuStyles.DrawPanel(panel);
            GameMenuStyles.DrawSubtitle(new Rect(panel.x + 12, panel.y + 5, width - 24, 22), "OBJETIVO ACTUAL");
            objectiveStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 15 };
            GUI.Label(new Rect(panel.x + 12, panel.y + 29, width - 24, 56), objective, objectiveStyle);
        }
    }
}
