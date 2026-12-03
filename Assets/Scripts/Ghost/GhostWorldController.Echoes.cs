using Fusion;
using UltimaCinta.Data;
using UltimaCinta.Interaction;
using UltimaCinta.Player;

namespace UltimaCinta.Ghost
{
    public sealed partial class GhostWorldController
    {
        [Networked] private int EchoStep { get; set; }
        [Networked] private PlayerRef Caller { get; set; }
        private int localEcho;
        public int Echo => IsNetworkSession ? EchoStep : localEcho;
        public int EchoStation(int step) => step switch
        {
            0 => ArchiveSymbol(0),
            1 => (ArchiveSymbol(0) + 1 + Frequency(0) % 2) % 3,
            2 => ArchiveSymbol(2),
            _ => (ArchiveSymbol(2) + 2 - Frequency(2) % 2) % 3
        };
        public string EchoHint
        {
            get
            {
                if (ReadPages != 7) return "Busca las tres notas. Al reunirlas podrás usar sus transmisores.";
                if (PairsPending) return PairHint;
                if (Echo >= 4) return "Ambos circuitos responden. Consulta el orden de los sellos en el diario.";
                if (Echo % 2 == 0) return (Echo == 0 ? "Telégrafo: llama desde " : "Caja de retorno: llama desde ") +
                    ArchiveInscription.Symbols[EchoStation(Echo)] + ".";
                return (Echo == 1 ? "Avanza " + (1 + Frequency(0) % 2) : "Retrocede " + (1 + Frequency(2) % 2)) +
                    " pasos desde la llamada: Polilla → Pozo → Campana → Polilla. En equipo responde otra persona.";
            }
        }

        public void SignalEcho(int station)
        {
            if (IsNetworkSession && !HasStateAuthority) RPC_SignalEcho(station, Echo);
            else ApplySignal(station, Echo, IsNetworkSession ? Runner.LocalPlayer : PlayerRef.None);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SignalEcho(int station, int expected, RpcInfo info = default) =>
            ApplySignal(station, expected, info.Source);

        private void ApplySignal(int station, int expected, PlayerRef actor)
        {
            if (PairsPending || Echo != expected || ReadPages != 7 || Echo >= 4 || station != EchoStation(Echo)) return;
            if (!IsNetworkSession) { localEcho++; return; }
            int living = 0;
            bool present = false;
            foreach (var player in NetworkPlayerAvatar.ActivePlayers)
            {
                if (!player || !player.IsNetworkStarted || player.ActiveRunner != Runner || player.Object.NetworkTypeId.IsSceneObject || player.IsDead) continue;
                if (IsHunter(player.Object.StateAuthority)) continue;
                living++;
                present |= player.Object.StateAuthority == actor;
            }
            if (!present || Echo % 2 == 1 && living > 1 && Caller == actor) return;
            Caller = actor;
            EchoStep++;
        }

        private static readonly string[][] Letters = {
            new[] { "Clara, hoy planté los lirios que te gustan. Dejé mis botas junto al pozo para no manchar la cocina. — Tomás",
                "Hermana, se hundió el brocal mientras Tomás bajaba a buscar el cubo. Lo oímos pedir cuerda hasta la madrugada.",
                "Sacamos a Tomás ahogado. Anoche volví a lavar dos huellas de codos del borde de nuestra cama. — Clara" },
            new[] { "Elías, he guardado tu sitio a la mesa. El médico dice que mañana podrás dejar el cuarto oscuro. — Ada",
                "Querida Ada, otra sábana manchada. Tapa el espejo del comedor. Quiero que recuerdes mi cara como era.",
                "Elías murió al desangrarse antes del alba. Hoy su servilleta estaba tibia y la silla, vuelta hacia mi puerta." },
            new[] { "Mamá, escondí las cucharas. Da tres golpes cuando quieras que empiece la búsqueda. — Inés",
                "Hermana, nadie oyó caer el aparador durante la tormenta. Cuando lo levantamos, Inés ya no respiraba.",
                "Hoy sonaron dos golpes en el cajón. Mi hijo dio el tercero. Ahora faltan dos cucharas. — Adela" },
            new[] { "Mateo ya reconoce mi canción. Agarra mi dedo entre los barrotes y espera a que empiece otra vez. — Julia",
                "Querida Julia, sube la cuna esta noche. El humo de la estufa se queda abajo cuando cierran las ventanas.",
                "El médico escribió asfixia por humo. Saqué la cuna vacía. Aún tengo que cantarle desde la puerta. — Julia" }
        };

        public static string Dossier(GhostType ghost) => ghost.SoundProfile switch
        {
            GhostSoundProfile.Ghoul => "Avanza a ras de suelo. Desde el pasillo se oye el roce de sus codos. El ruido de unos pasos basta para que cambie de rumbo.",
            GhostSoundProfile.Vampire => "Espera al otro lado de las habitaciones iluminadas. En la oscuridad se acerca y la batería de la cámara cae deprisa.",
            GhostSoundProfile.Poltergeist => "Su llegada se reconoce por los objetos que cambian de sitio. Golpea deprisa y suele volver antes de que la casa se calme.",
            _ => "Su silueta atraviesa los tabiques interiores. Puede aparecer junto a quien investiga sin hacer crujir una sola tabla."
        };

        public string Letter(int symbol) => CurrentType ? Letters[(int)CurrentType.SoundProfile][symbol] : "";
    }
}
