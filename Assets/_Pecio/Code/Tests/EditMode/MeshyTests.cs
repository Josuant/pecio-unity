// Pecio — los modelos de Meshy: papeles de los archivos del zip, el nombre corto y las preparaciones por carpeta.
using NUnit.Framework;
using Pecio.World.Logic;

namespace Pecio.Tests
{
    public class MeshyTests
    {
        const string Long = "Meshy_AI_fishing_sailboat_model_20261207_image-to-3d-texture";

        [Test]
        public void ReconoceLosArchivosDelZip()
        {
            Assert.That(MeshyNames.RoleOf(Long + ".fbx"), Is.EqualTo(MeshyNames.Role.Model));
            Assert.That(MeshyNames.RoleOf(Long + ".png"), Is.EqualTo(MeshyNames.Role.Color));
            Assert.That(MeshyNames.RoleOf(Long + "_metallic.png"), Is.EqualTo(MeshyNames.Role.Metal));
            Assert.That(MeshyNames.RoleOf(Long + "_normal.png"), Is.EqualTo(MeshyNames.Role.Normal));
            Assert.That(MeshyNames.RoleOf(Long + "_roughness.png"), Is.EqualTo(MeshyNames.Role.Roughness));
            Assert.That(MeshyNames.RoleOf("léeme.txt"), Is.EqualTo(MeshyNames.Role.Other));
            Assert.That(MeshyNames.Stem("D:/x/" + Long + "_metallic.png"), Is.EqualTo(Long));
            Assert.That(MeshyNames.Stem(Long + ".fbx"), Is.EqualTo(Long));
        }

        [Test]
        public void NombreCorto()
        {
            Assert.That(MeshyNames.Clean(Long), Is.EqualTo("FishingSailboat"));
            Assert.That(MeshyNames.Clean("Meshy_AI_Golden_Crown_20270101_text-to-3d"), Is.EqualTo("GoldenCrown"));
            Assert.That(MeshyNames.Clean("cofre-pirata"), Is.EqualTo("CofrePirata"), "un nombre ya puesto a mano se respeta");
            Assert.That(MeshyNames.Clean("Meshy_AI_20270101"), Is.EqualTo("Modelo"));
            Assert.That(MeshyNames.Clean("TreasureChest"), Is.EqualTo("TreasureChest"), "las mayúsculas de dentro se respetan");
            Assert.That(MeshyNames.Unique("Barca", n => n == "Barca" || n == "Barca2"), Is.EqualTo("Barca3"));
        }

        [Test]
        public void CadaCarpetaSuPreparacion()
        {
            var boat = MeshyNames.Presets["Boat"];
            Assert.That(boat.Size, Is.EqualTo(3.4), "la eslora del prototipo");
            Assert.That(boat.Base, Is.EqualTo("agua"));
            foreach (var p in MeshyNames.Presets.Values)
            {
                Assert.That(p.Tris, Is.InRange(1000, 50000));
                Assert.That(new[] { 512, 1024, 2048 }, Does.Contain(p.Texture));
                Assert.That(new[] { "largo", "alto", "max" }, Does.Contain(p.Measure));
            }
        }
    }
}
