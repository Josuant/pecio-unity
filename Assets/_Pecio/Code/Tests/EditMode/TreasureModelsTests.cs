// Pecio — cada tesoro encuentra su modelo por el nombre de la carpeta y lo monta al tamaño del prototipo.
using NUnit.Framework;
using Pecio.Treasure.Logic;

namespace Pecio.Tests
{
    public class TreasureModelsTests
    {
        [Test]
        public void LaCarpetaSeLlamaComoElObjeto()
        {
            Assert.That(TreasureModels.Matches("cofre", "Cofre"), Is.True);
            Assert.That(TreasureModels.Matches("perla_negra", "PerlaNegra"), Is.True);
            Assert.That(TreasureModels.Matches("perla", "PerlaNegra"), Is.False);
            Assert.That(TreasureModels.Matches("cofre", "TreasureChest"), Is.False);
            Assert.That(TreasureModels.Matches("cofre", null), Is.False);
        }

        [Test]
        public void ElCofreMideComoEnElPrototipo()
        {
            // main.js: el cofre aparece con escala 0,5 y mide 2,5 de largo → 1,25 m en el mundo
            double length = TreasureModels.Length("cofre", 3, 2);
            Assert.That(length * 0.5 / TreasureField.DefaultScale, Is.EqualTo(1.25).Within(1e-9));
            Assert.That(TreasureModels.Length("desconocido", 2, 1), Is.EqualTo(0.72).Within(1e-9), "sin dato, lo de la caja provisional");
        }
    }
}
