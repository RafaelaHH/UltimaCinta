using UltimaCinta.Data;

namespace UltimaCinta.Ghost
{
    internal static class TapeTrace
    {
        public static GhostEvidence Source(GhostSoundProfile profile) => profile switch
        {
            GhostSoundProfile.Ghoul => GhostEvidence.Writing,
            GhostSoundProfile.Vampire => GhostEvidence.FreezingTemperature,
            GhostSoundProfile.Poltergeist => GhostEvidence.Orbs,
            _ => GhostEvidence.EmfLevelFive
        };

        public static GhostEvidence Destination(GhostSoundProfile profile, bool alternate) => profile switch
        {
            GhostSoundProfile.Ghoul => alternate ? GhostEvidence.Orbs : GhostEvidence.FreezingTemperature,
            GhostSoundProfile.Vampire => alternate ? GhostEvidence.Writing : GhostEvidence.Apparition,
            GhostSoundProfile.Poltergeist => alternate ? GhostEvidence.FreezingTemperature : GhostEvidence.Writing,
            _ => alternate ? GhostEvidence.Writing : GhostEvidence.Apparition
        };

        public static string Sound(GhostSoundProfile profile) => profile switch
        {
            GhostSoundProfile.Ghoul => "Paso2",
            GhostSoundProfile.Vampire => "Susurro",
            GhostSoundProfile.Poltergeist => "Caida",
            _ => "Sollozo"
        };

        public static string Model(GhostSoundProfile profile) => profile switch
        {
            GhostSoundProfile.Ghoul => "Placa",
            GhostSoundProfile.Vampire => "Medallon",
            GhostSoundProfile.Poltergeist => "LlaveJuego",
            _ => "LlaveCuna"
        };

        public static string Residue(GhostSoundProfile profile) => profile switch
        {
            GhostSoundProfile.Ghoul => "placa del pozo",
            GhostSoundProfile.Vampire => "medallón de la visita",
            GhostSoundProfile.Poltergeist => "llave del juego",
            _ => "llave de la habitación tapiada"
        };

        public static string Place(GhostEvidence evidence) => evidence switch
        {
            GhostEvidence.Apparition => "detrás del marco del espejo del recibidor",
            GhostEvidence.Writing => "en el compartimento de la máquina de escribir del estudio",
            GhostEvidence.FreezingTemperature => "detrás de la fotografía del comedor",
            _ => "en el falso fondo de la estantería de la biblioteca"
        };

        public static string Reveal(GhostSoundProfile profile, GhostEvidence destination) => profile switch
        {
            GhostSoundProfile.Ghoul => "Unas pisadas de barro entran en el encuadre. Junto a la última alguien escribió: busca " + Place(destination) + ".",
            GhostSoundProfile.Vampire => "El cristal se oscurece. Su reflejo señala dónde escondió el medallón: " + Place(destination) + ".",
            GhostSoundProfile.Poltergeist => "Un libro salta entre dos fotogramas. En el hueco quedó una llave y una flecha hacia el escondite " + Place(destination) + ".",
            _ => "Detrás de la cuna aparece la puerta de antes del derrumbe. La mujer guarda la llave en un escondite " + Place(destination) + "."
        };
    }
}
