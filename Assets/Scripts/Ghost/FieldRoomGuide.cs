using UnityEngine;

namespace UltimaCinta.Ghost
{
    internal static class FieldRoomGuide
    {
        internal static string Name(string id) => id switch
        {
            "B-COR" => "Corredor",
            "B-ESC" => "Recinto de escalera S3",
            "B-RIT" => "Sala del ritual",
            "B-GEN" => "Generador",
            "B-BOD" => "Bodega",
            "B-CAL" => "Caldera",
            "G-SAL" => "Sala",
            "G-REC" => "Recibidor",
            "G-COM" => "Comedor",
            "G-COC" => "Cocina",
            "G-TV" => "Sala de TV",
            "G-DES" => "Despensa",
            "G-EST" => "Estudio",
            "G-BIB" => "Biblioteca",
            "G-BAN" => "Baño de visitas",
            "G-SER" => "Pasillo de servicio",
            "G-AMP" => "Ampliación",
            "G-GAR" => "Garaje",
            "U-D1" => "Dormitorio principal",
            "U-D2" => "Dormitorio 2",
            "U-D3" => "Dormitorio 3",
            "U-B1" => "Baño 1",
            "U-D4" => "Dormitorio 4",
            "U-D5" => "Dormitorio infantil",
            "U-COR" => "Pasillo central",
            "U-S1-HALL" => "Vestíbulo de escalera principal",
            "U-COR-E" => "Pasillo este",
            "U-B2" => "Baño 2",
            "U-COS" => "Cuarto de costura",
            "U-GAL-E" => "Galería del ala este, sobre despensa",
            "A-OPEN" => "Desván abierto",
            _ => id.StartsWith("G-") ? id.Substring(2) : id
        };

        internal static string Describe(Transform room) => room.name switch
        {
            "G-REC" => "Recibidor. A la derecha está el comedor. Al otro lado, la sala.",
            "G-COM" => "Este es el comedor. Las escaleras junto a la mesa bajan al sótano.",
            "B-ESC" => "Estas escaleras vuelven al comedor. El corredor lleva a la caldera.",
            "G-EST" => "Estudio. La puerta de acceso al primer piso se abre con la llave de la cajonera.",
            "U-D1" => "Dormitorio principal. La llave de la cajonera abre el acceso al sótano.",
            "U-S1-HALL" => "Descanso de la escalera. El pasillo lleva a los dormitorios.",
            "G-SER" => "Pasillo de servicio. Aquí está la caja de fusibles.",
            _ => Name(room.name) + ". Recorre la estancia y busca el siguiente acceso."
        };
    }
}
