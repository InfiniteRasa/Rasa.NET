using System.Collections.Generic;

namespace Rasa.Data
{
    /// <summary>
    /// The Bane goo the maps place (TerraBaneGooLake32mV01, 64mV01 and 128mV01, each a flat
    /// square): the height of its surface and the four world (x, z) corners of its footprint, in
    /// order around it, from the client's .map files. The mesh is the square from (-size, 0,
    /// -size) to (0, 0, 0) about its placement, turned by its rotation. A lake is a plane as a
    /// pond is, so it is kept as one (WaterSurface). Managers.RadiationMuck poisons whoever wades in one.
    /// </summary>
    public static class MuckSurfaces
    {
        public static readonly Dictionary<string, WaterSurface[]> ByMap = new()
        {
            ["adv_foreas_valverde_plateau_ustoryard"] = new[]
            {
                new WaterSurface(172.65f, 144f, 48f, 16f, 48f, 16f, -80f, 144f, -80f), // TerraBaneGooLake128mV01 at (144, 172.65, 48)
                new WaterSurface(175.58f, 64f, 156f, 0f, 156f, 0f, 92f, 64f, 92f), // TerraBaneGooLake64mV01 at (64, 175.58, 156), Waste Disposal
                new WaterSurface(175.58f, 132.4f, 155.65f, 68.4f, 155.65f, 68.4f, 91.65f, 132.4f, 91.65f), // TerraBaneGooLake64mV01 at (132.4, 175.58, 155.65)
                new WaterSurface(164f, 308f, -132f, 276f, -132f, 276f, -164f, 308f, -164f), // TerraBaneGooLake32mV01 at (308, 164, -132)
                new WaterSurface(164f, 276f, -132f, 244f, -132f, 244f, -164f, 276f, -164f), // TerraBaneGooLake32mV01 at (276, 164, -132)
                new WaterSurface(168.95f, 345.43f, 128.11f, 313.43f, 128.11f, 313.43f, 96.11f, 345.43f, 96.11f), // TerraBaneGooLake32mV01 at (345.43, 168.95, 128.11)
                new WaterSurface(168.95f, 274.15f, 137.23f, 296.78f, 114.61f, 319.41f, 137.23f, 296.78f, 159.86f), // TerraBaneGooLake32mV01 at (274.15, 168.95, 137.23), turned 225 degrees
            },
        };
    }
}
